using System.Text;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Citrine.Application;
using Citrine.Infrastructure;
using Citrine.Infrastructure.Data;
using Citrine.API.Hubs;

using Serilog;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

var builder = WebApplication.CreateBuilder(args);

// Initialize Firebase Admin SDK
try
{
    var keyPath = Path.Combine(builder.Environment.ContentRootPath, "firebase-service-account.json");
    if (File.Exists(keyPath) && FirebaseApp.DefaultInstance == null)
    {
        FirebaseApp.Create(new AppOptions()
        {
            Credential = GoogleCredential.FromFile(keyPath),
        });
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Firebase initialization failed: {ex.Message}");
}

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Host.UseSerilog();


// Add Clean Architecture Projects services
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

// Register Notification Dispatcher
builder.Services.AddScoped<Citrine.Application.Services.INotificationDispatcher, Citrine.API.Hubs.FirebaseNotificationDispatcher>();

// Add Controllers
builder.Services.AddControllers();

// Add SignalR
builder.Services.AddSignalR();

// Add Hangfire
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(Hangfire.CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHangfireServer();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .SetIsOriginAllowed((host) => true) // Allow any client (MAUI mobile, desktop, local web page)
              .AllowCredentials();
    });
});

// Configure JWT Authentication
var key = Encoding.ASCII.GetBytes(builder.Configuration["Jwt:Key"] ?? "SUPER_SECRET_KEY_FOR_CITRINE_ENTERPRISE_MAUI_12345");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "CitrineAPI",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "CitrineClient",
        ValidateLifetime = true
    };

    // Add support for token authentication in SignalR connection queries
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Citrine API", Version = "v1" });
    
    // JWT Security Scheme definition
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Citrine API v1"));
}

app.UseRouting();

// Hangfire Dashboard (restrict access in production)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    // Authorization = new[] { new MyAuthorizationFilter() } // TODO: Secure in production
});

app.UseCors("CorsPolicy");

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<LocationHub>("/hubs/location");
app.MapHub<NotificationHub>("/hubs/notifications");

// Auto-migrate and seed the database on startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<CitrineDbContext>();
        await DbInitializer.SeedAsync(context);

        // Schedule Hangfire Recurring Jobs
        var recurringJobManager = services.GetRequiredService<Hangfire.IRecurringJobManager>();
        // Run daily at 8:00 PM IST (which is 14:30 UTC)
        // Cron expression: minute hour day month day-of-week
        recurringJobManager.AddOrUpdate<Citrine.Application.Jobs.AutoCheckoutJob>(
            "AutoCheckoutJob",
            job => job.RunAsync(),
            "0 20 * * *",
            new Hangfire.RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")
            });

        // Leave Jobs
        recurringJobManager.AddOrUpdate<Citrine.Application.Jobs.MonthlyLeaveAccrualJob>(
            "MonthlyLeaveAccrualJob",
            job => job.RunAsync(),
            "0 0 1 * *", // 1st of every month at midnight
            new Hangfire.RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")
            });

        recurringJobManager.AddOrUpdate<Citrine.Application.Jobs.QuarterlyLeaveResetJob>(
            "QuarterlyLeaveResetJob",
            job => job.RunAsync(),
            "0 0 1 1,4,7,10 *", // 1st of Jan, Apr, Jul, Oct at midnight
            new Hangfire.RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time")
            });
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating or seeding the database.");
    }
    
}

app.Run();
