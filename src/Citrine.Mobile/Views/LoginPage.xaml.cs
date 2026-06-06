using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        
        MainThread.BeginInvokeOnMainThread(async () => 
        {
            try
            {
                var apiService = ((LoginViewModel)BindingContext).ApiService;
                if (await apiService.RestoreSessionAsync())
                {
                    if (apiService.UserRole == "Admin" || apiService.UserRole == "HR")
                    {
                        await Shell.Current.GoToAsync("//AdminHub");
                    }
                    else if (apiService.UserRole == "Manager")
                    {
                        await Shell.Current.GoToAsync("//ManagerHub");
                    }
                    else
                    {
                        await Shell.Current.GoToAsync("//EmployeeHub");
                    }
                    return;
                }

                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                }
            }
            catch
            {
                // Safety catch to guarantee the app never crashes on startup
            }
        });
    }
}
