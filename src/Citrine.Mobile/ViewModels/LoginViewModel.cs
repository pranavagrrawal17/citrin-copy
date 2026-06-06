using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Microsoft.Maui.Controls;

namespace Citrine.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    [ObservableProperty]
    private string _email = "john@citrine.com"; // Seeded default for easier testing

    [ObservableProperty]
    private string _password = "User@123"; // Seeded default for easier testing

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    public LoginViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Login";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please fill in all fields.";
            HasError = true;
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        HasError = false;

        try
        {
            var success = await ApiService.LoginAsync(Email, Password);
            if (success)
            {
                // Set Shell Route parameters or navigate based on role
                if (ApiService.UserRole == "Admin" || ApiService.UserRole == "HR")
                {
                    await Shell.Current.GoToAsync("//AdminHub");
                }
                else if (ApiService.UserRole == "Manager")
                {
                    await Shell.Current.GoToAsync("//ManagerHub");
                }
                else
                {
                    await Shell.Current.GoToAsync("//EmployeeHub");
                }
            }
            else
            {
                ErrorMessage = "Invalid credentials. Please try again.";
                HasError = true;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Connection error: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
