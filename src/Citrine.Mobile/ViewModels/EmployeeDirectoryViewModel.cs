using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;
using System;

namespace Citrine.Mobile.ViewModels;

public partial class EmployeeDirectoryViewModel : BaseViewModel
{
    [ObservableProperty]
    private ObservableCollection<EmployeeDto> _employees = new();

    private List<EmployeeDto> _allEmployees = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private bool _isRefreshing;

    public EmployeeDirectoryViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Directory";
    }

    [RelayCommand]
    private async Task LoadEmployeesAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            IsRefreshing = true;
            
            var employees = await ApiService.GetEmployeesAsync();
            
            _allEmployees = employees.ToList();
            PerformSearch(); // Populates Employees based on current search query
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load employees: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    public void PerformSearch()
    {
        Employees.Clear();
        var query = SearchQuery?.Trim().ToLowerInvariant();
        
        if (string.IsNullOrWhiteSpace(query))
        {
            foreach (var emp in _allEmployees)
            {
                Employees.Add(emp);
            }
        }
        else
        {
            var filtered = _allEmployees.Where(e => 
                (e.FirstName != null && e.FirstName.ToLowerInvariant().Contains(query)) ||
                (e.LastName != null && e.LastName.ToLowerInvariant().Contains(query)) ||
                (e.Email != null && e.Email.ToLowerInvariant().Contains(query)) ||
                (e.DepartmentName != null && e.DepartmentName.ToLowerInvariant().Contains(query)) ||
                (e.Designation != null && e.Designation.ToLowerInvariant().Contains(query))
            );
            
            foreach (var emp in filtered)
            {
                Employees.Add(emp);
            }
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        PerformSearch();
    }

    [ObservableProperty]
    private EmployeeDto? _selectedEmployee;

    [RelayCommand]
    private async Task EmployeeSelectedAsync()
    {
        if (SelectedEmployee == null) return;
        
        var employee = SelectedEmployee;
        
        if (Microsoft.Maui.Controls.Application.Current?.MainPage != null)
        {
            await Microsoft.Maui.Controls.Shell.Current.GoToAsync("EmployeeDetailsPage", new Dictionary<string, object>
            {
                { "Employee", employee }
            });
        }
        
        SelectedEmployee = null;
    }
}
