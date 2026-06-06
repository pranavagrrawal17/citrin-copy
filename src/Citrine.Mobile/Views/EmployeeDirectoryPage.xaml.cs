using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class EmployeeDirectoryPage : ContentPage
{
    private readonly EmployeeDirectoryViewModel _viewModel;

    public EmployeeDirectoryPage(EmployeeDirectoryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadEmployeesCommand.Execute(null);
    }
}
