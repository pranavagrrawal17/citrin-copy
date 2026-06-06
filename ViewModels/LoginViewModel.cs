using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Maui.Services;
using Microsoft.Maui.Storage;

namespace Citrine.Maui.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly IApiService _apiService;

        public LoginViewModel(IApiService apiService)
        {
            _apiService = apiService;
            LoginCommand = new AsyncRelayCommand(LoginAsync);
        }

        [ObservableProperty]
        private string username;

        [ObservableProperty]
        private string password;

        public IAsyncRelayCommand LoginCommand { get; }

        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
                return;

            var token = await _apiService.LoginAsync(Username, Password);
            if (!string.IsNullOrEmpty(token))
            {
                // Store token securely (Preferences for demo)
                Preferences.Set("AuthToken", token);
                // Navigate to Dashboard
                await Shell.Current.GoToAsync("//DashboardPage");
            }
        }
    }
}
