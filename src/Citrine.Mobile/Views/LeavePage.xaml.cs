using Microsoft.Maui.Controls;
using Citrine.Mobile.ViewModels;

namespace Citrine.Mobile.Views;

public partial class LeavePage : ContentPage
{
    private readonly LeaveViewModel _viewModel;

    public LeavePage(LeaveViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadLeavesCommand.ExecuteAsync(null);
    }
}
