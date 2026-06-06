using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;
using Microsoft.Maui.Controls;

namespace Citrine.Mobile.ViewModels;

public class CalendarDay
{
    public int Day { get; set; }
    public DateTime Date { get; set; }
    public bool IsCurrentMonth { get; set; }
    public bool IsToday { get; set; }
    public string Status { get; set; } // null, "Approved", "Pending", "Rejected"
    
    public string BackgroundColor => Status switch {
        "Approved" => "#55E6C1",
        "Pending" => "#FECA57",
        "Rejected" => "#FF6B6B",
        _ => IsToday ? "#6C5CE7" : "Transparent"
    };

    public string TextColor => Status != null ? "#12121A" : (IsCurrentMonth ? "#FFFFFF" : "#747D8C");
    public string FontAttributes => IsToday || Status != null ? "Bold" : "None";
}

public partial class LeaveViewModel : BaseViewModel
{
    [ObservableProperty]
    private LeaveTypeDto? _selectedLeaveType;

    public ObservableCollection<LeaveTypeDto> LeaveTypes { get; } = new();

    [ObservableProperty]
    private int _totalLeaves;

    [ObservableProperty]
    private int _usedLeaves;

    [ObservableProperty]
    private int _remainingLeaves;

    [ObservableProperty]
    private int _pendingRequests;

    [ObservableProperty]
    private DateTime _startDate = DateTime.Today;

    [ObservableProperty]
    private DateTime _endDate = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private string _reason = string.Empty;

    public ObservableCollection<LeaveRequestDto> MyLeaves { get; } = new();

    public ObservableCollection<CalendarDay> CalendarDays { get; } = new();

    [ObservableProperty]
    private string _currentMonthYear = DateTime.Today.ToString("MMMM yyyy");

    public LeaveViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Leave Manager";
    }

    [RelayCommand]
    public async Task LoadLeavesAsync()
    {
        IsBusy = true;
        try
        {
            var profile = await ApiService.GetProfileAsync();
            if (profile != null)
            {
                if (profile.TryGetValue("TotalLeaves", out var totalObj) && int.TryParse(totalObj?.ToString(), out int total))
                    TotalLeaves = total;
                if (profile.TryGetValue("UsedLeaves", out var usedObj) && int.TryParse(usedObj?.ToString(), out int used))
                    UsedLeaves = used;
                if (profile.TryGetValue("RemainingLeaves", out var remObj) && int.TryParse(remObj?.ToString(), out int rem))
                    RemainingLeaves = rem;
                if (profile.TryGetValue("PendingRequests", out var pendObj) && int.TryParse(pendObj?.ToString(), out int pend))
                    PendingRequests = pend;
            }

            var types = await ApiService.GetLeaveTypesAsync();
            LeaveTypes.Clear();
            foreach (var type in types)
            {
                LeaveTypes.Add(type);
            }
            if (SelectedLeaveType == null && LeaveTypes.Count > 0)
                SelectedLeaveType = LeaveTypes[0];

            var leaves = await ApiService.GetMyLeavesAsync();
            MyLeaves.Clear();
            foreach (var leave in leaves)
            {
                MyLeaves.Add(leave);
            }

            GenerateCalendar(DateTime.Today.Year, DateTime.Today.Month);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading leaves: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void GenerateCalendar(int year, int month)
    {
        CalendarDays.Clear();
        CurrentMonthYear = new DateTime(year, month, 1).ToString("MMMM yyyy");

        var firstDayOfMonth = new DateTime(year, month, 1);
        int daysInMonth = DateTime.DaysInMonth(year, month);
        
        // Find what day of week the 1st is (Sunday=0, Monday=1, ...)
        int startDayOfWeek = (int)firstDayOfMonth.DayOfWeek;
        
        // Add padding days from previous month
        var prevMonth = firstDayOfMonth.AddMonths(-1);
        int daysInPrevMonth = DateTime.DaysInMonth(prevMonth.Year, prevMonth.Month);
        for (int i = startDayOfWeek - 1; i >= 0; i--)
        {
            CalendarDays.Add(new CalendarDay
            {
                Day = daysInPrevMonth - i,
                Date = new DateTime(prevMonth.Year, prevMonth.Month, daysInPrevMonth - i),
                IsCurrentMonth = false
            });
        }

        // Add current month days
        for (int i = 1; i <= daysInMonth; i++)
        {
            var date = new DateTime(year, month, i);
            var status = GetLeaveStatusForDate(date);
            
            CalendarDays.Add(new CalendarDay
            {
                Day = i,
                Date = date,
                IsCurrentMonth = true,
                IsToday = date == DateTime.Today,
                Status = status
            });
        }

        // Add padding days for next month
        int remainingSlots = 42 - CalendarDays.Count; // 6 rows * 7 days
        var nextMonth = firstDayOfMonth.AddMonths(1);
        for (int i = 1; i <= remainingSlots; i++)
        {
            CalendarDays.Add(new CalendarDay
            {
                Day = i,
                Date = new DateTime(nextMonth.Year, nextMonth.Month, i),
                IsCurrentMonth = false
            });
        }
    }

    private string GetLeaveStatusForDate(DateTime date)
    {
        foreach (var leave in MyLeaves)
        {
            if (date >= leave.StartDate.Date && date <= leave.EndDate.Date)
            {
                return leave.Status;
            }
        }
        return null;
    }

    [RelayCommand]
    private async Task SubmitLeaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Reason))
        {
            await Shell.Current.DisplayAlert("Validation", "Please specify a reason for the leave request.", "OK");
            return;
        }

        if (EndDate < StartDate)
        {
            await Shell.Current.DisplayAlert("Validation", "End date cannot be prior to start date.", "OK");
            return;
        }

        if (SelectedLeaveType == null)
        {
            await Shell.Current.DisplayAlert("Validation", "Please select a leave type.", "OK");
            return;
        }

        IsBusy = true;
        try
        {
            var result = await ApiService.ApplyLeaveAsync(new ApplyLeaveRequest
            {
                LeaveType = SelectedLeaveType.LeaveName,
                StartDate = StartDate,
                EndDate = EndDate,
                Reason = Reason
            });

            if (result != null)
            {
                await Shell.Current.DisplayAlert("Applied", "Your leave application has been submitted successfully.", "OK");
                Reason = string.Empty;
                await LoadLeavesAsync();
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "Could not submit leave application. Please retry.", "OK");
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
    private async Task CancelLeaveAsync(LeaveRequestDto leave)
    {
        if (leave == null) return;
        
        bool confirm = await Shell.Current.DisplayAlert("Confirm", "Are you sure you want to cancel this leave?", "Yes", "No");
        if (!confirm) return;

        IsBusy = true;
        try
        {
            var success = await ApiService.CancelLeaveAsync(leave.Id);
            if (success)
            {
                await Shell.Current.DisplayAlert("Success", "Leave request cancelled successfully.", "OK");
                await LoadLeavesAsync();
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "Could not cancel this leave. It may already be approved or rejected.", "OK");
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
}
