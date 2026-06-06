using System;
using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class AdminDashboardPage : ContentPage
{
    private readonly AdminDashboardViewModel _viewModel;

    public AdminDashboardPage(AdminDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.RefreshStatsCommand.ExecuteAsync(null);
    }

    private async void OnNavigateToTracking(object sender, EventArgs e)
    {
        // Navigate to the live tracker
        await Shell.Current.GoToAsync("//LiveTrackingPage");
    }
}
