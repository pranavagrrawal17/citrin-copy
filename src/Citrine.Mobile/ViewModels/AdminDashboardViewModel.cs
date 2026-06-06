using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;

namespace Citrine.Mobile.ViewModels;

public partial class AdminDashboardViewModel : BaseViewModel
{
    [ObservableProperty]
    private DashboardStatsDto? _stats;

    [ObservableProperty]
    private string _adminName = string.Empty;

    public ObservableCollection<LeaveRequestDto> PendingLeaves { get; } = new();
    
    public ObservableCollection<AttendanceRecordDto> TodayAttendances { get; } = new();

    public AdminDashboardViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Management Portal";
        _ = RefreshStatsAsync();
    }

    [RelayCommand]
    public async Task RefreshStatsAsync()
    {
        IsBusy = true;
        try
        {
            AdminName = ApiService.UserFullName;

            // Fetch live aggregated stats
            var adminStats = await ApiService.GetAdminStatsAsync();
            if (adminStats != null)
            {
                Stats = adminStats;
            }

            // Fetch pending leaves
            var leaves = await ApiService.GetPendingLeavesAsync();
            PendingLeaves.Clear();
            foreach (var leave in leaves)
            {
                PendingLeaves.Add(leave);
            }

            // Fetch today's attendances
            var attendances = await ApiService.GetTodayAttendancesAsync();
            TodayAttendances.Clear();
            foreach (var att in attendances)
            {
                TodayAttendances.Add(att);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Admin Stats loading error: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ApproveLeaveAsync(LeaveRequestDto leave)
    {
        if (leave == null) return;
        await ActionLeaveRequestAsync(leave.Id, true);
    }

    [RelayCommand]
    public async Task RejectLeaveAsync(LeaveRequestDto leave)
    {
        if (leave == null) return;
        
        string reason = await Shell.Current.DisplayPromptAsync("Reject Leave", "Enter rejection reason:", "Submit", "Cancel");
        if (reason == null) return; // Cancelled

        await ActionLeaveRequestAsync(leave.Id, false, reason);
    }

    private async Task ActionLeaveRequestAsync(int leaveId, bool approve, string? reason = null)
    {
        IsBusy = true;
        try
        {
            var success = await ApiService.ActionLeaveAsync(new ApproveLeaveRequest
            {
                LeaveRequestId = leaveId,
                Approve = approve,
                RejectionReason = reason
            });

            if (success)
            {
                await Shell.Current.DisplayAlert("Success", $"Leave request {(approve ? "approved" : "rejected")} successfully.", "OK");
                await RefreshStatsAsync();
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "Could not complete action. Try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenMapAsync(string address)
    {
        if (string.IsNullOrEmpty(address)) return;
        try
        {
            var parts = address.Split(new[] { "Lat:", ", Lon:" }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                string latStr = parts[0].Trim();
                string lonStr = parts[1].Trim();
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync($"https://www.google.com/maps/search/?api=1&query={latStr},{lonStr}");
            }
            else
            {
                await Microsoft.Maui.ApplicationModel.Launcher.OpenAsync($"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(address)}");
            }
        }
        catch { }
    }

    [RelayCommand]
    public async Task SendNotificationAsync()
    {
        IsBusy = true;
        List<EmployeeDto>? employees = null;
        try
        {
            employees = await ApiService.GetEmployeesAsync();
        }
        catch { }
        finally { IsBusy = false; }

        int? targetUserId = null;

        if (employees != null && employees.Count > 0)
        {
            string selection = await Shell.Current.DisplayActionSheet("Select Audience", "Cancel", null, "All Employees", "Specific Employee");
            if (selection == "Cancel" || string.IsNullOrEmpty(selection)) return;

            if (selection == "Specific Employee")
            {
                var names = employees.Select(e => e.FullName).ToArray();
                string selectedName = await Shell.Current.DisplayActionSheet("Select Employee", "Cancel", null, names);
                if (selectedName == "Cancel" || string.IsNullOrEmpty(selectedName)) return;

                var emp = employees.FirstOrDefault(e => e.FullName == selectedName);
                if (emp != null)
                {
                    targetUserId = emp.Id;
                }
            }
        }

        var title = await Shell.Current.DisplayPromptAsync("Send Notification", "Enter title:", "Send", "Cancel");
        if (string.IsNullOrWhiteSpace(title)) return;
        var message = await Shell.Current.DisplayPromptAsync("Send Notification", "Enter message:", "Send", "Cancel");
        if (string.IsNullOrWhiteSpace(message)) return;

        var request = new SendNotificationRequest
        {
            Title = title,
            Message = message,
            EmployeeId = targetUserId
        };
        IsBusy = true;
        try
        {
            var success = await ApiService.SendNotificationAsync(request);
            if (success)
                await Shell.Current.DisplayAlert("Success", "Notification sent.", "OK");
            else
                await Shell.Current.DisplayAlert("Error", "Failed to send notification.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task NavigateToAddEmployeeAsync()
    {
        await Shell.Current.GoToAsync("AddEmployeePage");
    }
}
