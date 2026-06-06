using Citrine.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace Citrine.Mobile.Views;

public partial class NotificationsPage : ContentPage
{
    public NotificationsPage(NotificationsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is NotificationsViewModel vm)
        {
            _ = vm.LoadNotificationsAsync();
        }
    }
}
