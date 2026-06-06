using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;
using Microsoft.Maui.Controls;
using System;

namespace Citrine.Mobile.ViewModels;

public partial class AddEmployeeViewModel : BaseViewModel
{
    [ObservableProperty]
    private string _firstName = string.Empty;

    [ObservableProperty]
    private string _lastName = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private System.Collections.ObjectModel.ObservableCollection<RoleDto> _roles = new();

    [ObservableProperty]
    private RoleDto? _selectedRole;

    [ObservableProperty]
    private string _mobileNumber = string.Empty;

    [ObservableProperty]
    private string _designation = string.Empty;

    [ObservableProperty]
    private string _departmentName = string.Empty;

    [ObservableProperty]
    private string _employeeCode = string.Empty;

    [ObservableProperty]
    private DateTime _doj = DateTime.Today;

    [ObservableProperty]
    private DateTime _dob = DateTime.Today.AddYears(-25);

    [ObservableProperty]
    private string _address1 = string.Empty;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _officerFullName = string.Empty;

    [ObservableProperty]
    private string _sectionName = string.Empty;

    [ObservableProperty]
    private string _managerName = string.Empty;

    [ObservableProperty]
    private string _fax = string.Empty;

    [ObservableProperty]
    private string _branchName = string.Empty;

    [ObservableProperty]
    private string _address2 = string.Empty;

    [ObservableProperty]
    private string _mobileNumber2 = string.Empty;

    [ObservableProperty]
    private string _fatherName = string.Empty;

    [ObservableProperty]
    private string _motherName = string.Empty;

    [ObservableProperty]
    private string _keyResponsibilities = string.Empty;

    public AddEmployeeViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Add Employee";
    }

    public async Task InitializeAsync()
    {
        var roles = await ApiService.GetRolesAsync();
        Roles.Clear();
        foreach (var r in roles)
        {
            Roles.Add(r);
        }
    }

    [RelayCommand]
    private async Task SaveEmployeeAsync()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            await Shell.Current.DisplayAlert("Error", "First Name, Email, and Password are required.", "OK");
            return;
        }

        if (IsBusy) return;

        IsBusy = true;

        try
        {
            var request = new RegisterRequest
            {
                FirstName = FirstName,
                LastName = LastName,
                Email = Email,
                Password = Password,
                Role = SelectedRole?.RoleName ?? "Employee",
                RoleId = SelectedRole?.Id,
                MobileNumber = MobileNumber,
                Designation = Designation,
                DepartmentName = DepartmentName,
                EmployeeCode = EmployeeCode,
                DOJ = Doj,
                DOB = Dob,
                Address1 = Address1,
                Username = Username,
                OfficerFullName = OfficerFullName,
                SectionName = SectionName,
                ManagerName = ManagerName,
                Fax = Fax,
                BranchName = BranchName,
                Address2 = Address2,
                MobileNumber2 = MobileNumber2,
                FatherName = FatherName,
                MotherName = MotherName,
                KeyResponsibilities = KeyResponsibilities,
                DepartmentId = null // Defaulting to null/General for simplicity from mobile
            };

            var success = await ApiService.RegisterAsync(request);

            if (success)
            {
                await Shell.Current.DisplayAlert("Success", "Employee added successfully.", "OK");
                await Shell.Current.GoToAsync("..");
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "Email already in use or registration failed.", "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"Registration error: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
