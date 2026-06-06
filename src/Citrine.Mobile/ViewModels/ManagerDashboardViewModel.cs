using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;

namespace Citrine.Mobile.ViewModels;

public partial class ManagerDashboardViewModel : BaseViewModel
{
    [ObservableProperty]
    private DashboardStatsDto? _stats;

    [ObservableProperty]
    private string _managerName = string.Empty;

    public ObservableCollection<LeaveRequestDto> PendingLeaves { get; } = new();

    public ObservableCollection<AttendanceRecordDto> TodayAttendances { get; } = new();

    public ObservableCollection<EmployeeDto> TeamMembers { get; } = new();

    public ManagerDashboardViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Manager Portal";
    }

    [RelayCommand]
    public async Task RefreshStatsAsync()
    {
        IsBusy = true;
        try
        {
            ManagerName = ApiService.UserFullName;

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

            // Fetch team members filtered by manager
            var team = await ApiService.GetEmployeesAsync();
            TeamMembers.Clear();
            foreach (var emp in team)
            {
                if (emp.ManagerId.HasValue && emp.ManagerId.Value == ApiService.UserId)
                {
                    TeamMembers.Add(emp);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Manager Stats loading error: {ex.Message}");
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
}
