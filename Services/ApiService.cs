using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Citrine.Maui.Services;

namespace Citrine.Maui.Services
{
    public class ApiService : IApiService
    {
        private readonly HttpClient _httpClient;
        // If using Android Emulator, use http://10.0.2.2:5055/api
        // If using iOS Simulator or testing on Mac, use http://localhost:5055/api
        // If using a physical device, use your Mac's IP address (e.g., http://192.168.1.10:5055/api)
        private readonly string _baseUrl = "http://localhost:5055/api"; 
        public ApiService()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(_baseUrl)
            };
        }

        private void AddAuthHeader(string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<string> LoginAsync(string email, string password)
        {
            var payload = new { Email = email, Password = password };
            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("/auth/login", content);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            // Assuming API returns { token: "..." }
            dynamic result = JsonConvert.DeserializeObject(json);
            return result.token;
        }

        public async Task<List<EmployeeDto>> GetEmployeesAsync(string token)
        {
            AddAuthHeader(token);
            var response = await _httpClient.GetAsync("/employees");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<EmployeeDto>>(json);
        }

        public async Task<List<LeaveTypeDto>> GetLeaveTypesAsync(string token)
        {
            AddAuthHeader(token);
            var response = await _httpClient.GetAsync("/leavetypes");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<LeaveTypeDto>>(json);
        }

        public async Task<ProfileDto> GetProfileAsync(string token)
        {
            AddAuthHeader(token);
            var response = await _httpClient.GetAsync("/profile");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<ProfileDto>(json);
        }

        public class ProfileDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }
            public string ProfileImageUrl { get; set; }
        }
	public async Task<List<LeaveRecordDto>> GetLeaveHistoryAsync(string token)
	{
		AddAuthHeader(token);
		var response = await _httpClient.GetAsync("/leaves/history");
		response.EnsureSuccessStatusCode();
		var json = await response.Content.ReadAsStringAsync();
		return JsonConvert.DeserializeObject<List<LeaveRecordDto>>(json);
	}

            var response = await _httpClient.GetAsync("/leaves/history");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<LeaveRecordDto>>(json);
        }

        public async Task<List<NotificationDto>> GetNotificationsAsync(string token)
        {
            AddAuthHeader(token);
            var response = await _httpClient.GetAsync("/notifications");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<NotificationDto>>(json);
        }
    }
}
