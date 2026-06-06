using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Citrine.Mobile.Services;
using Citrine.Shared.Models;

namespace Citrine.Mobile.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    [ObservableProperty]
    private string _userFullName = string.Empty;

    [ObservableProperty]
    private string _userRole = string.Empty;

    [ObservableProperty]
    private string _activeAttendanceStatus = "Not Checked In";

    [ObservableProperty]
    private string _statusColor = "#FF7675"; // Coral

    public class ProfileAttribute
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public ObservableCollection<AttendanceRecordDto> RecentLogs { get; } = new();
    public ObservableCollection<HolidayDto> UpcomingHolidays { get; } = new();
    public ObservableCollection<ProfileAttribute> ExtendedAttributes { get; } = new();

    [ObservableProperty]
    private string _profilePictureUrl = string.Empty;

    [ObservableProperty]
    private string _profileInitials = "U";

    [ObservableProperty]
    private string _userEmailDisplay = "✉️ ...";

    [ObservableProperty]
    private string _userDeptDisplay = "🏢 ...";

    [ObservableProperty]
    private EmployeeDurationStatsDto? _durationStats;

    [ObservableProperty]
    private bool _isProfileModalVisible;

    [ObservableProperty]
    private int _unreadNotificationCount;

    [ObservableProperty]
    private bool _hasUnreadNotifications;

    [RelayCommand]
    public void OpenProfileModal() => IsProfileModalVisible = true;

    [RelayCommand]
    public void CloseProfileModal() => IsProfileModalVisible = false;

    [RelayCommand]
    public async Task GoToNotifications()
    {
        try
        {
            // Switch to the Notifications tab depending on Role
            if (UserRole == "Admin")
                await Microsoft.Maui.Controls.Shell.Current.GoToAsync("//AdminNotificationsPage");
            else if (UserRole == "Manager")
                await Microsoft.Maui.Controls.Shell.Current.GoToAsync("//ManagerNotificationsPage");
            else
                await Microsoft.Maui.Controls.Shell.Current.GoToAsync("//NotificationsPage");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Notification navigation failed: {ex}");
            // Fallback to purely relative if the explicit tab routing fails
            try { await Microsoft.Maui.Controls.Shell.Current.GoToAsync("NotificationsPage"); } catch { }
        }
    }

    public DashboardViewModel(IApiService apiService) : base(apiService)
    {
        Title = "Dashboard";
    }

    [RelayCommand]
    public async Task LoadDashboardDataAsync()
    {
        IsBusy = true;
        try
        {
            UserFullName = ApiService.UserFullName;
            UserRole = ApiService.UserRole;

            // Fetch dynamic profile
            var profile = await ApiService.GetProfileAsync();
            if (profile != null)
            {
                ExtendedAttributes.Clear();
                var skipKeys = new List<string> { "Id", "UsersRegistrationId", "Password", "PasswordHash", "ProfilePictureUrl", "ProfileImagePath", "AadhaarPath", "AdditionalCertificatePath", "GraduationMarksheetPath", "PanPath", "ResumePath", "TenthMarksheetPath", "TwelfthMarksheetPath", "GeofenceLatitude", "GeofenceLongitude", "GeofenceRadiusInMeters" };

                string firstName = "Employee";
                string lastName = "";

                foreach (var kvp in profile)
                {
                    if (skipKeys.Contains(kvp.Key) || kvp.Value == null || string.IsNullOrWhiteSpace(kvp.Value.ToString())) continue;

                    var formattedKey = System.Text.RegularExpressions.Regex.Replace(kvp.Key, "([A-Z])", " $1").Trim();
                    ExtendedAttributes.Add(new ProfileAttribute { Key = formattedKey, Value = kvp.Value.ToString()! });

                    if (kvp.Key == "FirstName") firstName = kvp.Value.ToString()!;
                    if (kvp.Key == "LastName") lastName = kvp.Value.ToString()!;
                    if (kvp.Key == "Email") UserEmailDisplay = $"✉️ {kvp.Value}";
                    if (kvp.Key == "DepartmentName") UserDeptDisplay = $"🏢 {kvp.Value}";
                    if (kvp.Key == "ProfilePictureUrl") ProfilePictureUrl = kvp.Value.ToString()!;
                }

                UserFullName = $"{firstName} {lastName}".Trim();
                ProfileInitials = $"{(string.IsNullOrEmpty(firstName) ? "U" : firstName[0].ToString())}{(string.IsNullOrEmpty(lastName) ? "" : lastName[0].ToString())}".ToUpper();
            }

            // Fetch active attendance
            var active = await ApiService.GetActiveAttendanceAsync();
            if (active != null)
            {
                ActiveAttendanceStatus = $"Checked In since {active.CheckInTime:t}";
                StatusColor = "#55E6C1"; // Mint Green
            }
            else
            {
                ActiveAttendanceStatus = "Not Clocked In Today";
                StatusColor = "#FF7675"; // Coral
            }

            // Fetch duration analytics
            var stats = await ApiService.GetDurationStatsAsync();
            if (stats != null)
            {
                DurationStats = stats;
            }

            // Fetch recent attendance history
            var history = await ApiService.GetAttendanceHistoryAsync(Citrine.Shared.Utils.TimeHelper.GetIstTime().AddDays(-7), Citrine.Shared.Utils.TimeHelper.GetIstTime());
            RecentLogs.Clear();
            foreach (var log in history)
            {
                RecentLogs.Add(log);
            }

            // Fetch upcoming holidays
            var holidays = await ApiService.GetUpcomingHolidaysAsync();
            UpcomingHolidays.Clear();
            foreach (var holiday in holidays)
            {
                // Only show upcoming holidays from today onwards
                if (holiday.HolidayDate.Date >= Citrine.Shared.Utils.TimeHelper.GetIstTime().Date)
                {
                    UpcomingHolidays.Add(holiday);
                }
            }

            // Fetch notifications for unread count
            var notifications = await ApiService.GetNotificationsAsync();
            int unread = 0;
            foreach (var n in notifications) {
                if (!n.IsRead) unread++;
            }
            UnreadNotificationCount = unread;
            HasUnreadNotifications = unread > 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dashboard loading error: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
