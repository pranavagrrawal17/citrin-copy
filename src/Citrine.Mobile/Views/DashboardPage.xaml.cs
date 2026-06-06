using System;
using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _viewModel;

    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadDashboardDataCommand.ExecuteAsync(null);
    }

    private async void OnNavigateToAttendance(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//AttendancePage");
    }

    private async void OnNavigateToLeaves(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//LeavePage");
    }
}
