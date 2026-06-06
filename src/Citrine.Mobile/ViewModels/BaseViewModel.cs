using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;

namespace Citrine.Mobile.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    public IApiService ApiService { get; }

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    public BaseViewModel(IApiService apiService)
    {
        ApiService = apiService;
    }

    [RelayCommand]
    public async Task LogoutAsync()
    {
        ApiService.Logout();
        await Microsoft.Maui.Controls.Shell.Current.GoToAsync("//LoginPage");
    }
}
