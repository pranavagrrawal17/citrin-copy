using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Maui.Services;

namespace Citrine.Maui.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        private readonly IPreferences _preferences;

        public DashboardViewModel(IApiService apiService, IPreferences preferences)
        {
            _apiService = apiService;
            _preferences = preferences;
            Employees = new ObservableCollection<EmployeeDto>();
            LoadDataCommand = new AsyncRelayCommand(LoadDataAsync);
        }

        private async Task LoadDataAsync()
        {
            var token = _preferences.Get("AuthToken", string.Empty);
            if (string.IsNullOrEmpty(token)) return;
            var list = await _apiService.GetEmployeesAsync(token);
            Employees.Clear();
            foreach (var emp in list)
                Employees.Add(emp);
        }

    }
}
