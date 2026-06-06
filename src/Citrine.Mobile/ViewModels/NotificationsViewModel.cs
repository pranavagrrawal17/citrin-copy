using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;

namespace Citrine.Mobile.ViewModels;

public partial class NotificationsViewModel : BaseViewModel
{
    public ObservableCollection<NotificationDto> Notifications { get; } = new();

    [ObservableProperty]
    private bool _isAdmin;

    [ObservableProperty]
    private string _broadcastTitle = string.Empty;

    [ObservableProperty]
    private string _broadcastMessage = string.Empty;

    public NotificationsViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Notifications";
        IsAdmin = apiService.UserRole == "Admin";
    }

    [RelayCommand]
    public async Task LoadNotificationsAsync()
    {
        IsBusy = true;
        try
        {
            var notifications = await ApiService.GetNotificationsAsync();
            Notifications.Clear();
            foreach (var note in notifications)
            {
                Notifications.Add(note);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading notifications: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task MarkAsReadAsync(NotificationDto notification)
    {
        if (notification == null || notification.IsRead) return;

        IsBusy = true;
        try
        {
            var success = await ApiService.MarkNotificationReadAsync(notification.Id);
            if (success)
            {
                notification.IsRead = true;
                await LoadNotificationsAsync(); // Refresh list to update UI
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error marking read: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SendBroadcastAsync()
    {
        if (string.IsNullOrWhiteSpace(BroadcastTitle) || string.IsNullOrWhiteSpace(BroadcastMessage))
        {
            await Microsoft.Maui.Controls.Shell.Current.DisplayAlert("Error", "Title and Message are required.", "OK");
            return;
        }

        IsBusy = true;
        try
        {
            var success = await ApiService.SendNotificationAsync(new SendNotificationRequest
            {
                Title = BroadcastTitle,
                Message = BroadcastMessage,
                EmployeeId = null
            });

            if (success)
            {
                BroadcastTitle = string.Empty;
                BroadcastMessage = string.Empty;
                await Microsoft.Maui.Controls.Shell.Current.DisplayAlert("Success", "Broadcast sent to all employees.", "OK");
                await LoadNotificationsAsync();
            }
            else
            {
                await Microsoft.Maui.Controls.Shell.Current.DisplayAlert("Error", "Failed to send broadcast.", "OK");
            }
        }
        catch (Exception ex)
        {
            await Microsoft.Maui.Controls.Shell.Current.DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
