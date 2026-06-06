using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Citrine.Domain.Interfaces;
using Citrine.Infrastructure.Data;
using Citrine.Infrastructure.Repositories;

namespace Citrine.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure EF Core DbContext for SQL Server
        services.AddDbContext<CitrineDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                b => {
                    b.MigrationsAssembly(typeof(CitrineDbContext).Assembly.FullName);
                    b.MigrationsHistoryTable("__CitrineMigrationsHistory");
                }));

        services.AddDbContext<NotificationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("NotificationConnection")));

        // Register Repositories
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<ILocationLogRepository, LocationLogRepository>();
        services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        return services;
    }
}
