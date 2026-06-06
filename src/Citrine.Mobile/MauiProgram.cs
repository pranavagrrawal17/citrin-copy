using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using Plugin.LocalNotification;
using Microsoft.Maui.LifecycleEvents;

namespace Citrine.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseMauiMaps()
            .UseLocalNotification()
            .RegisterFirebaseServices()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

#if ANDROID
        Microsoft.Maui.Handlers.WebViewHandler.Mapper.AppendToMapping("GeolocationPermission", (handler, view) =>
        {
            try
            {
                if (handler.PlatformView != null)
                {
                    handler.PlatformView.SetWebChromeClient(new CustomWebChromeClient());
                }
            }
            catch { }
        });
#endif

		// Register Services
		builder.Services.AddSingleton<Services.IApiService, Services.ApiService>();
		builder.Services.AddSingleton<Services.ILocationTrackerService, Services.LocationTrackerService>();

		// Register ViewModels
		builder.Services.AddTransient<ViewModels.LoginViewModel>();
		builder.Services.AddTransient<ViewModels.DashboardViewModel>();
		builder.Services.AddTransient<ViewModels.AttendanceViewModel>();
		builder.Services.AddTransient<ViewModels.LeaveViewModel>();
		builder.Services.AddTransient<ViewModels.AdminDashboardViewModel>();
		builder.Services.AddTransient<ViewModels.LiveTrackingViewModel>();
		builder.Services.AddTransient<ViewModels.EmployeeDirectoryViewModel>();
		builder.Services.AddTransient<ViewModels.EmployeeDetailsViewModel>();
		builder.Services.AddTransient<ViewModels.AddEmployeeViewModel>();
		builder.Services.AddTransient<ViewModels.NotificationsViewModel>();
		builder.Services.AddTransient<ViewModels.ManagerDashboardViewModel>();

		// Register Views/Pages
		builder.Services.AddTransient<Views.LoginPage>();
		builder.Services.AddTransient<Views.DashboardPage>();
		builder.Services.AddTransient<Views.AttendancePage>();
		builder.Services.AddTransient<Views.LeavePage>();
		builder.Services.AddTransient<Views.AdminDashboardPage>();
		builder.Services.AddTransient<Views.LiveTrackingPage>();
		builder.Services.AddTransient<Views.EmployeeDirectoryPage>();
		builder.Services.AddTransient<Views.EmployeeDetailsPage>();
		builder.Services.AddTransient<Views.AddEmployeePage>();
		builder.Services.AddTransient<Views.NotificationsPage>();

		return builder.Build();
	}

    private static MauiAppBuilder RegisterFirebaseServices(this MauiAppBuilder builder)
    {
        return builder;
    }
}
