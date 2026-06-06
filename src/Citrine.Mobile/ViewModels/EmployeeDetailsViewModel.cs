using CommunityToolkit.Mvvm.ComponentModel;
using Citrine.Shared.Models;
using Microsoft.Maui.Controls;

namespace Citrine.Mobile.ViewModels;

[QueryProperty(nameof(Employee), "Employee")]
public partial class EmployeeDetailsViewModel : BaseViewModel
{
    [ObservableProperty]
    private EmployeeDto? _employee;

    public EmployeeDetailsViewModel() : base(null!) // No API service needed right now
    {
        Title = "Employee Profile";
    }
}
