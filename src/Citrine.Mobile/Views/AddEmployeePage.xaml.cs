using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class AddEmployeePage : ContentPage
{
    public AddEmployeePage(AddEmployeeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is AddEmployeeViewModel vm)
        {
            await vm.InitializeAsync();
        }
    }
}
