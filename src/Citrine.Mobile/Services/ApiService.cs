using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Citrine.Shared.Models;
using Microsoft.Maui.Devices;
using Plugin.LocalNotification;

namespace Citrine.Mobile.Services;

public class ApiService : IApiService
{
    private readonly HttpClient _httpClient;

    private static readonly string BaseUrl = "http://192.168.29.36:5050/api/";

    public string AuthToken { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;

    public ApiService()
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private void SetAuthorizationHeader()
    {
        if (!string.IsNullOrEmpty(AuthToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AuthToken);
        }
    }

    public async Task<bool> LoginAsync(string email, string password)
    {
        try
        {
            string deviceId = DeviceInfo.Current.Model;
            try
            {
#if ANDROID
                if (Microsoft.Maui.Devices.DeviceInfo.Current.Version.Major >= 13)
                {
                    var status = await Microsoft.Maui.ApplicationModel.Permissions.CheckStatusAsync<Microsoft.Maui.ApplicationModel.Permissions.PostNotifications>();
                    if (status != Microsoft.Maui.ApplicationModel.PermissionStatus.Granted)
                    {
                        await Microsoft.Maui.ApplicationModel.Permissions.RequestAsync<Microsoft.Maui.ApplicationModel.Permissions.PostNotifications>();
                    }
                }
#endif
                // Try to get FCM Token
                await Plugin.Firebase.CloudMessaging.CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
                var token = await Plugin.Firebase.CloudMessaging.CrossFirebaseCloudMessaging.Current.GetTokenAsync();
                if (!string.IsNullOrEmpty(token))
                {
                    deviceId = token;
                }
                
                // Subscribe to broadcast topic
                await Plugin.Firebase.CloudMessaging.CrossFirebaseCloudMessaging.Current.SubscribeToTopicAsync("all");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FCM Token error: {ex.Message}");
            }

            var response = await _httpClient.PostAsJsonAsync("auth/login", new LoginRequest
            {
                Email = email,
                Password = password,
                DeviceId = deviceId
            });

            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (data != null)
                {
                    AuthToken = data.Token;
                    UserId = data.UserId;
                    UserEmail = data.Email;
                    UserRole = data.Role;
                    UserFullName = $"{data.FirstName} {data.LastName}".Trim();
                    SetAuthorizationHeader();
                    
                    // Save to Preferences
                    Microsoft.Maui.Storage.Preferences.Default.Set("AuthToken", AuthToken);
                    Microsoft.Maui.Storage.Preferences.Default.Set("UserId", UserId.ToString());
                    Microsoft.Maui.Storage.Preferences.Default.Set("UserEmail", UserEmail);
                    Microsoft.Maui.Storage.Preferences.Default.Set("UserRole", UserRole);
                    Microsoft.Maui.Storage.Preferences.Default.Set("UserFullName", UserFullName);
                    
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Login connection error: {ex.Message}");
        }
        return false;
    }

    public Task<bool> RestoreSessionAsync()
    {
        var token = Microsoft.Maui.Storage.Preferences.Default.Get("AuthToken", string.Empty);
        if (string.IsNullOrEmpty(token)) return Task.FromResult(false);

        AuthToken = token;
        UserId = int.TryParse(Microsoft.Maui.Storage.Preferences.Default.Get("UserId", "0"), out var id) ? id : 0;
        UserEmail = Microsoft.Maui.Storage.Preferences.Default.Get("UserEmail", "");
        UserRole = Microsoft.Maui.Storage.Preferences.Default.Get("UserRole", "");
        UserFullName = Microsoft.Maui.Storage.Preferences.Default.Get("UserFullName", "");

        SetAuthorizationHeader();
        return Task.FromResult(true);
    }

    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("auth/register", request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public void Logout()
    {
        AuthToken = string.Empty;
        UserId = 0;
        UserEmail = string.Empty;
        UserRole = string.Empty;
        UserFullName = string.Empty;
        _httpClient.DefaultRequestHeaders.Authorization = null;

        Microsoft.Maui.Storage.Preferences.Default.Remove("AuthToken");
        Microsoft.Maui.Storage.Preferences.Default.Remove("UserId");
        Microsoft.Maui.Storage.Preferences.Default.Remove("UserEmail");
        Microsoft.Maui.Storage.Preferences.Default.Remove("UserRole");
        Microsoft.Maui.Storage.Preferences.Default.Remove("UserFullName");

        Microsoft.Maui.Storage.SecureStorage.Default.RemoveAll();
    }

    public async Task<Dictionary<string, object>?> GetProfileAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("employee/me");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
            }
        }
        catch {}
        return null;
    }

    public async Task<AttendanceRecordDto?> GetActiveAttendanceAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("attendance/active");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<AttendanceRecordDto>();
            }
        }
        catch {}
        return null;
    }

    public async Task<AttendanceRecordDto?> CheckInAsync(double lat, double lon, string address, string selfieBase64, bool isMockLocation)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("attendance/check-in", new CheckInRequest
            {
                Latitude = lat,
                Longitude = lon,
                Address = address,
                SelfieBase64 = selfieBase64,
                DeviceInfo = $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model} ({DeviceInfo.Current.VersionString})",
                IsMockLocation = isMockLocation
            });

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<AttendanceRecordDto>();
            }
            else
            {
                var errObj = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                if (errObj != null && errObj.TryGetValue("message", out var errMsg))
                {
                    throw new InvalidOperationException(errMsg);
                }
            }
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Network error marking check-in: {ex.Message}");
        }
        return null;
    }

    public async Task<AttendanceRecordDto?> CheckOutAsync(double lat, double lon, string address, string selfieBase64, bool isMockLocation)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("attendance/check-out", new CheckOutRequest
            {
                Latitude = lat,
                Longitude = lon,
                Address = address,
                SelfieBase64 = selfieBase64,
                IsMockLocation = isMockLocation
            });

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<AttendanceRecordDto>();
            }
            else
            {
                var errObj = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                if (errObj != null && errObj.TryGetValue("message", out var errMsg))
                {
                    throw new InvalidOperationException(errMsg);
                }
            }
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Network error marking check-out: {ex.Message}");
        }
        return null;
    }

    public async Task<List<AttendanceRecordDto>> GetAttendanceHistoryAsync(DateTime start, DateTime end)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync($"attendance/history?startDate={start:s}&endDate={end:s}");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<AttendanceRecordDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<List<AttendanceRecordDto>> GetTodayAttendancesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("attendance/today");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<AttendanceRecordDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<EmployeeDurationStatsDto?> GetDurationStatsAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("attendance/stats/duration");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<EmployeeDurationStatsDto>();
            }
        }
        catch {}
        return null;
    }

    public async Task<List<LeaveRequestDto>> GetMyLeavesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("leave/my-leaves");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<LeaveRequestDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<List<LeaveRequestDto>> GetPendingLeavesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("leave/pending");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<LeaveRequestDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<List<LeaveTypeDto>> GetLeaveTypesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("leave/types");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<LeaveTypeDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<LeaveRequestDto?> ApplyLeaveAsync(ApplyLeaveRequest request)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("leave/apply", request);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<LeaveRequestDto>();
            }
            else
            {
                var errObj = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                if (errObj != null && errObj.TryGetValue("message", out var errMsg))
                {
                    throw new InvalidOperationException(errMsg);
                }
            }
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Network error applying leave: {ex.Message}");
        }
        return null;
    }

    public async Task<bool> ActionLeaveAsync(ApproveLeaveRequest request)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("leave/action", request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> CancelLeaveAsync(int id)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.DeleteAsync($"leave/{id}");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<NotificationDto>> GetNotificationsAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("notification");
            if (response.IsSuccessStatusCode)
            {
                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<List<NotificationDto>>>();
                return wrapper?.Data ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<bool> MarkNotificationReadAsync(int notificationId)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsync($"notification/{notificationId}/read", null);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> SendNotificationAsync(SendNotificationRequest request)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("notification", request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<DashboardStatsDto?> GetAdminStatsAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("dashboard/stats");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<DashboardStatsDto>();
            }
        }
        catch {}
        return null;
    }

    public async Task<List<EmployeeDto>> GetEmployeesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            string endpoint = UserRole == "Manager" ? "employee/team" : "employee";
            var response = await _httpClient.GetAsync(endpoint);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<EmployeeDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<bool> UpdateGeofenceAsync(UpdateGeofenceRequest request)
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("employee/geofence", request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<List<HolidayDto>> GetUpcomingHolidaysAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("holiday");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<HolidayDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }

    public async Task<List<RoleDto>> GetRolesAsync()
    {
        try
        {
            SetAuthorizationHeader();
            var response = await _httpClient.GetAsync("employee/roles");
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<RoleDto>>() ?? new();
            }
        }
        catch {}
        return new();
    }
}
