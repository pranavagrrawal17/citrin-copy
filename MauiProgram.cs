using Microsoft.Extensions.Logging;

namespace Citrine.Maui;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder.Services.AddSingleton<IApiService, ApiService>();
            builder.Services.AddHttpClient("ApiClient", client => {
                var config = builder.Configuration;
                client.BaseAddress = new Uri(config["ApiBaseUrl"] ?? "https://example.com/api/");
                client.DefaultRequestHeaders.Add("ApiKey", config["ApiKey"] ?? "");
            });
            builder.Services.AddTransient<ViewModels.LoginViewModel>();
            builder.Services.AddTransient<ViewModels.DashboardViewModel>();
            builder.Services.AddTransient<ViewModels.ApplyLeaveViewModel>();
            builder.Services.AddTransient<ViewModels.LeaveHistoryViewModel>();
            builder.Services.AddTransient<ViewModels.AdminEmployeesViewModel>();
            builder.Services.AddTransient<ViewModels.NotificationsViewModel>();
            builder.Services.AddTransient<ViewModels.ProfileViewModel>();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
