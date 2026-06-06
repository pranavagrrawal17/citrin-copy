using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Maui.Services;

namespace Citrine.Maui.ViewModels
{
    public partial class AdminEmployeesViewModel : ObservableObject
    {
        private readonly IApiService _apiService;

        public AdminEmployeesViewModel(IApiService apiService)
        {
            _apiService = apiService;
            Employees = new ObservableCollection<EmployeeDto>();
            LoadEmployeesCommand = new AsyncRelayCommand(LoadEmployeesAsync);
            AddEmployeeCommand = new AsyncRelayCommand(AddEmployeeAsync);
            EditEmployeeCommand = new AsyncRelayCommand<EmployeeDto>(EditEmployeeAsync);
            DeleteEmployeeCommand = new AsyncRelayCommand<EmployeeDto>(DeleteEmployeeAsync);
        }

        public ObservableCollection<EmployeeDto> Employees { get; }

        public IAsyncRelayCommand LoadEmployeesCommand { get; }
        public IAsyncRelayCommand AddEmployeeCommand { get; }
        public IAsyncRelayCommand<EmployeeDto> EditEmployeeCommand { get; }
        public IAsyncRelayCommand<EmployeeDto> DeleteEmployeeCommand { get; }

        private async Task LoadEmployeesAsync()
        {
            // In a real app, token would be retrieved from preferences; using empty token for demo.
            var token = string.Empty;
            var list = await _apiService.GetAllEmployeesAsync(token);
            Employees.Clear();
            foreach (var emp in list)
                Employees.Add(emp);
        }

        private async Task AddEmployeeAsync()
        {
            // Placeholder: create a dummy employee. Replace with proper UI dialog in production.
            var newEmp = new EmployeeDto
            {
                Name = "New Employee",
                Email = "new@example.com",
                ProfileImagePath = string.Empty,
                TotalLeaves = 0,
                UsedLeaves = 0,
                RemainingLeaves = 0,
                PendingRequests = 0
            };
            var token = string.Empty;
            await _apiService.AddEmployeeAsync(newEmp, token);
            await LoadEmployeesAsync();
        }

        private async Task EditEmployeeAsync(EmployeeDto employee)
        {
            if (employee == null) return;
            // For demo purposes we just toggle the name slightly.
            employee.Name = employee.Name + " (Edited)";
            var token = string.Empty;
            await _apiService.UpdateEmployeeAsync(employee, token);
            await LoadEmployeesAsync();
        }

        private async Task DeleteEmployeeAsync(EmployeeDto employee)
        {
            if (employee == null) return;
            var token = string.Empty;
            await _apiService.DeleteEmployeeAsync(employee.Id, token);
            await LoadEmployeesAsync();
        }
    }
}
