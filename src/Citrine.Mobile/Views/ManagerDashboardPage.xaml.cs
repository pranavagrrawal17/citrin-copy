using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class ManagerDashboardPage : ContentPage
{
    private readonly ManagerDashboardViewModel _viewModel;

    public ManagerDashboardPage(ManagerDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.RefreshStatsCommand.Execute(null);
    }
}
