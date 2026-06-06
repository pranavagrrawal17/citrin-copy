using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.Graphics;
#if ANDROID || IOS || MACCATALYST || WINDOWS
using Microsoft.Maui.Graphics.Platform;
#endif
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Media;

namespace Citrine.Mobile.ViewModels;

public partial class AttendanceViewModel : BaseViewModel
{
    private readonly ILocationTrackerService _locationTracker;

    [ObservableProperty]
    private string _checkButtonText = "Mark Attendance";

    [ObservableProperty]
    private string _statusInfo = "Ready to mark check-in";

    [ObservableProperty]
    private bool _isClockedIn;

    [ObservableProperty]
    private string _currentClockTime = string.Empty;

    public System.Collections.ObjectModel.ObservableCollection<Citrine.Shared.Models.AttendanceRecordDto> AttendanceHistory { get; } = new();

    [ObservableProperty]
    private string _officeGeofenceDetails = "Geofence: Standard (200m)";

    [ObservableProperty]
    private string _timeSpent = "00:00:00";

    [ObservableProperty]
    private string _activeCheckInAddress = string.Empty;

    private DateTime? _checkInTime;
    private TimeSpan _previouslySpentToday = TimeSpan.Zero;

    public AttendanceViewModel(
        IApiService apiService,
        ILocationTrackerService locationTracker) : base(apiService)
    {
        _locationTracker = locationTracker;
        Title = "Mark Attendance";
        
        // Timer for clock and time spent display
        Device.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            CurrentClockTime = Citrine.Shared.Utils.TimeHelper.GetIstTime().ToString("hh:mm:ss tt");
            if (IsClockedIn && _checkInTime.HasValue)
            {
                var diff = (Citrine.Shared.Utils.TimeHelper.GetIstTime() - _checkInTime.Value) + _previouslySpentToday;
                TimeSpent = $"{(int)diff.TotalHours:00}:{diff.Minutes:00}:{diff.Seconds:00}";
            }
            else if (!IsClockedIn && _previouslySpentToday > TimeSpan.Zero)
            {
                TimeSpent = $"{(int)_previouslySpentToday.TotalHours:00}:{_previouslySpentToday.Minutes:00}:{_previouslySpentToday.Seconds:00}";
            }
            return true; // Keep running
        });
    }

    [RelayCommand]
    public async Task RefreshStateAsync()
    {
        IsBusy = true;
        try
        {
            var active = await ApiService.GetActiveAttendanceAsync();
            if (active != null)
            {
                IsClockedIn = true;
                CheckButtonText = "CLOCK OUT";
                _checkInTime = active.CheckInTime;
                ActiveCheckInAddress = active.CheckInAddress ?? string.Empty;
                StatusInfo = $"Clocked-in at: {active.CheckInTime:g}\nLocation: {active.CheckInAddress}";
                
                // Keep tracking alive
                if (!_locationTracker.IsTracking)
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (status == PermissionStatus.Granted)
                    {
                        await _locationTracker.StartTrackingAsync();
                    }
                }
            }
            else
            {
                IsClockedIn = false;
                CheckButtonText = "CLOCK IN";
                _checkInTime = null;
                TimeSpent = "00:00:00";
                ActiveCheckInAddress = string.Empty;
                StatusInfo = "Ready to clock in. Ensure GPS is enabled.";
            }

            // Fetch History
            var now = Citrine.Shared.Utils.TimeHelper.GetIstTime();
            var history = await ApiService.GetAttendanceHistoryAsync(new DateTime(now.Year, now.Month, 1), new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month)));
            AttendanceHistory.Clear();
            
            TimeSpan previouslySpentToday = TimeSpan.Zero;
            var todayDate = now.Date;

            foreach (var rec in history)
            {
                AttendanceHistory.Add(rec);
                if (rec.CheckInTime.Date == todayDate && rec.CheckOutTime.HasValue)
                {
                    previouslySpentToday += (rec.CheckOutTime.Value - rec.CheckInTime);
                }
            }
            _previouslySpentToday = previouslySpentToday;
            
            if (!IsClockedIn)
            {
                TimeSpent = $"{(int)_previouslySpentToday.TotalHours:00}:{_previouslySpentToday.Minutes:00}:{_previouslySpentToday.Seconds:00}";
            }
            
            var profile = await ApiService.GetActiveAttendanceAsync(); // Placeholder check
        }
        catch (Exception ex)
        {
            StatusInfo = $"Error refreshing: {ex.Message}";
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
    private async Task ToggleClockStatusAsync()
    {
        IsBusy = true;
        StatusInfo = "Acquiring location...";

        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    await Shell.Current.DisplayAlert("Permission Denied", "Cannot check-in without location permissions.", "OK");
                    StatusInfo = "Location permission denied.";
                    IsBusy = false;
                    return;
                }
            }

            // Acquire current GPS position
            var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(15));
            var location = await Geolocation.Default.GetLocationAsync(request);

            if (location == null)
            {
                await Shell.Current.DisplayAlert("GPS Error", "Could not capture GPS location. Turn on Location Services.", "OK");
                StatusInfo = "Failed to acquire location coordinates.";
                return;
            }

            string address = $"Lat: {location.Latitude.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)}, Lon: {location.Longitude.ToString("F5", System.Globalization.CultureInfo.InvariantCulture)}";

            string selfieBase64 = "";
            if (MediaPicker.Default.IsCaptureSupported)
            {
                var cameraStatus = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (cameraStatus != PermissionStatus.Granted)
                {
                    cameraStatus = await Permissions.RequestAsync<Permissions.Camera>();
                    if (cameraStatus != PermissionStatus.Granted)
                    {
                        await Shell.Current.DisplayAlert("Permission Denied", "Cannot mark attendance without camera access.", "OK");
                        StatusInfo = "Camera permission denied.";
                        IsBusy = false;
                        return;
                    }
                }

                try
                {
                    var photo = await MediaPicker.Default.CapturePhotoAsync();
                    if (photo != null)
                    {
                        using var stream = await photo.OpenReadAsync();
#if ANDROID || IOS || MACCATALYST || WINDOWS
                        Microsoft.Maui.Graphics.IImage image = PlatformImage.FromStream(stream);
                        if (image != null)
                        {
                            var newImage = image.Downsize(600, true);
                            var bytes = newImage.AsBytes(ImageFormat.Jpeg, 0.7f);
                            selfieBase64 = Convert.ToBase64String(bytes);
                        }
                        else
                        {
                            using var ms = new MemoryStream();
                            await stream.CopyToAsync(ms);
                            selfieBase64 = Convert.ToBase64String(ms.ToArray());
                        }
#else
                        using var ms = new MemoryStream();
                        await stream.CopyToAsync(ms);
                        selfieBase64 = Convert.ToBase64String(ms.ToArray());
#endif
                        StatusInfo = "Photo captured and compressed successfully.";
                    }
                    else
                    {
                        await Shell.Current.DisplayAlert("Required", "You must take a photo to mark your attendance.", "OK");
                        IsBusy = false;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    await Shell.Current.DisplayAlert("Camera Error", $"Could not capture photo: {ex.Message}", "OK");
                    IsBusy = false;
                    return;
                }
            }
            else
            {
                await Shell.Current.DisplayAlert("Not Supported", "Camera capture is not supported on this device. Attendance cannot be marked.", "OK");
                IsBusy = false;
                return;
            }

            if (!IsClockedIn)
            {
                // CLOCK IN
                var result = await ApiService.CheckInAsync(location.Latitude, location.Longitude, address, selfieBase64, location.IsFromMockProvider);
                if (result != null)
                {
                    IsClockedIn = true;
                    CheckButtonText = "CLOCK OUT";
                    _checkInTime = result.CheckInTime;
                    ActiveCheckInAddress = address;
                    StatusInfo = $"Successfully clocked in!\nTime: {result.CheckInTime:t}";
                    
                    // Start background GPS tracker
                    await _locationTracker.StartTrackingAsync();
                    await Shell.Current.DisplayAlert("Success", "Clock-in recorded. Background tracking active.", "OK");
                }
            }
            else
            {
                // CLOCK OUT
                var result = await ApiService.CheckOutAsync(location.Latitude, location.Longitude, address, selfieBase64, location.IsFromMockProvider);
                if (result != null)
                {
                    IsClockedIn = false;
                    CheckButtonText = "CLOCK IN";
                    _checkInTime = null;
                    StatusInfo = $"Successfully clocked out!\nTime: {result.CheckOutTime:t}";

                    // Stop background GPS tracker
                    await _locationTracker.StopTrackingAsync();
                    await Shell.Current.DisplayAlert("Success", "Clock-out recorded. Background tracking disabled.", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Attendance Alert", ex.Message, "OK");
            StatusInfo = $"Failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
