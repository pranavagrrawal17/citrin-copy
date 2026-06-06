using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Domain.Entities;
using Citrine.Domain.Enums;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;
using SkiaSharp;

namespace Citrine.Application.Services;

public class AttendanceService : IAttendanceService
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEmployeeRepository _employeeRepository;

    // Default corporate office geofence coordinates (Updated to exact Bhopal location)
    private const double DefaultOfficeLatitude = 23.1794;
    private const double DefaultOfficeLongitude = 77.4553;
    private const double DefaultGeofenceRadius = 15000.0; // 15 km radius for testing

    public AttendanceService(
        IAttendanceRepository attendanceRepository,
        IEmployeeRepository employeeRepository)
    {
        _attendanceRepository = attendanceRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<AttendanceRecordDto?> GetActiveRecordAsync(int employeeId)
    {
        var record = await _attendanceRepository.GetActiveRecordAsync(employeeId, Citrine.Shared.Utils.TimeHelper.GetIstTime());
        if (record == null) return null;

        return MapToDto(record);
    }

    public async Task<AttendanceRecordDto?> CheckInAsync(int employeeId, CheckInRequest request)
    {
        var employee = await _employeeRepository.GetByIdAsync(employeeId);
        if (employee == null) return null;

        if (request.IsMockLocation)
        {
            throw new InvalidOperationException("Fake GPS / Mock Location detected. Check-in rejected.");
        }

        // Check if there is already an active check-in today
        var activeRecord = await _attendanceRepository.GetActiveRecordAsync(employeeId, Citrine.Shared.Utils.TimeHelper.GetIstTime());
        if (activeRecord != null)
        {
            return MapToDto(activeRecord); // Already checked in
        }

        // Geofence coordinates to validate against
        double officeLat = employee.GeofenceLatitude ?? DefaultOfficeLatitude;
        double officeLon = employee.GeofenceLongitude ?? DefaultOfficeLongitude;
        double radius = employee.GeofenceRadiusInMeters ?? DefaultGeofenceRadius;

        double distance = CalculateDistance(request.Latitude, request.Longitude, officeLat, officeLon);

        if (employee.WorkLocation == Citrine.Domain.Enums.WorkLocationType.InOffice)
        {
            if (distance > radius)
            {
                throw new InvalidOperationException($"You must be within {Math.Round(radius)}m of the office to check in. You are currently {Math.Round(distance)}m away.");
            }
            // For InOffice employees, DO NOT update their Geofence coordinates with their check-in location,
            // otherwise the office location gets overwritten by their phone's location!
        }
        else
        {
            // For OutOffice employees, they can check in from anywhere.
            // We just update their location coordinates so we know their last known check-in location.
            employee.GeofenceLatitude = request.Latitude;
            employee.GeofenceLongitude = request.Longitude;
            await _employeeRepository.UpdateAsync(employee);
        }

        // Determine late/present status (standard shift start 9:00 AM, buffer to 9:15 AM)
        var checkInTime = Citrine.Shared.Utils.TimeHelper.GetIstTime();
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(checkInTime, TimeZoneInfo.Local);
        var status = AttendanceStatus.OnTime;
        if (localTime.Hour > 9 || (localTime.Hour == 9 && localTime.Minute > 15))
        {
            status = AttendanceStatus.Late;
        }

        // Create attendance record
        var record = new AttendanceRecord
        {
            EmployeeId = employeeId,
            EmployeeName = $"{employee.FirstName} {employee.LastName}".Trim(),
            EmployeeEmail = employee.Email,
            CheckInTime = checkInTime,
            CheckInLatitude = request.Latitude,
            CheckInLongitude = request.Longitude,
            CheckInAddress = request.Address ?? $"Lat: {request.Latitude:F4}, Lon: {request.Longitude:F4}",
            CheckInSelfieUrl = await ProcessSelfieAsync(employeeId, request.SelfieBase64, "in", request.Latitude, request.Longitude, request.Address),
            Status = status,
            DeviceInfo = request.DeviceInfo,
            DistanceFromOfficeInMeters = distance,
            IsFakeGpsDetected = false // Anti-spoofing placeholder
        };

        await _attendanceRepository.AddAsync(record);
        
        // Populate navigation property for mapping
        record.Employee = employee;

        return MapToDto(record);
    }

    public async Task<AttendanceRecordDto?> CheckOutAsync(int employeeId, CheckOutRequest request)
    {
        var record = await _attendanceRepository.GetActiveRecordAsync(employeeId, Citrine.Shared.Utils.TimeHelper.GetIstTime());
        if (record == null)
        {
            throw new InvalidOperationException("You must check-in before checking-out.");
        }

        if (request.IsMockLocation)
        {
            throw new InvalidOperationException("Fake GPS / Mock Location detected. Check-out rejected.");
        }

        var employee = await _employeeRepository.GetByIdAsync(employeeId);

        double officeLat = employee?.GeofenceLatitude ?? DefaultOfficeLatitude;
        double officeLon = employee?.GeofenceLongitude ?? DefaultOfficeLongitude;
        double distance = CalculateDistance(request.Latitude, request.Longitude, officeLat, officeLon);
        double radius = employee?.GeofenceRadiusInMeters ?? DefaultGeofenceRadius;

        if (employee?.WorkLocation == Citrine.Domain.Enums.WorkLocationType.InOffice)
        {
            if (distance > radius)
            {
                throw new InvalidOperationException($"You must be within {Math.Round(radius)}m of the office to check out. You are currently {Math.Round(distance)}m away.");
            }
        }

        record.CheckOutTime = Citrine.Shared.Utils.TimeHelper.GetIstTime();
        record.CheckOutLatitude = request.Latitude;
        record.CheckOutLongitude = request.Longitude;
        record.CheckOutAddress = request.Address ?? $"Lat: {request.Latitude:F4}, Lon: {request.Longitude:F4}";
        record.CheckOutSelfieUrl = await ProcessSelfieAsync(employeeId, request.SelfieBase64, "out", request.Latitude, request.Longitude, request.Address);
        
        // Duration and HalfDay logic
        var duration = record.CheckOutTime.Value - record.CheckInTime;
        if (duration.TotalHours < 4.0 && record.Status != AttendanceStatus.Absent)
        {
            record.Status = AttendanceStatus.HalfDay;
        }

        // Update distance calculation (average or check-out distance)
        record.DistanceFromOfficeInMeters = (record.DistanceFromOfficeInMeters + distance) / 2.0;

        await _attendanceRepository.UpdateAsync(record);

        if (employee != null)
        {
            record.Employee = employee;
        }

        return MapToDto(record);
    }

    public async Task<EmployeeDurationStatsDto> GetEmployeeDurationStatsAsync(int employeeId)
    {
        var now = Citrine.Shared.Utils.TimeHelper.GetIstTime();
        // Calculate start of current week (Monday)
        var daysToSubtract = (int)now.DayOfWeek - (int)DayOfWeek.Monday;
        if (daysToSubtract < 0) daysToSubtract += 7;
        var startOfWeek = now.Date.AddDays(-daysToSubtract);
        
        var records = await _attendanceRepository.FindAsync(r => r.EmployeeId == employeeId && r.CheckInTime >= startOfWeek);
        
        double weeklyHours = 0;
        double overtimeHours = 0;
        
        foreach (var record in records)
        {
            if (record.CheckOutTime.HasValue)
            {
                var duration = record.CheckOutTime.Value - record.CheckInTime;
                var hours = duration.TotalHours;
                weeklyHours += hours;
                if (hours > 9.0) // 9 hours is a standard shift
                {
                    overtimeHours += (hours - 9.0);
                }
            }
        }

        // Productivity score: simple mock calculation (100% if 40 hours reached or proportional)
        double targetWeeklyHours = 45.0; // 9 hours * 5 days
        double productivityScore = Math.Min(100.0, (weeklyHours / targetWeeklyHours) * 100.0);

        return new EmployeeDurationStatsDto
        {
            WeeklyHours = Math.Round(weeklyHours, 2),
            OvertimeHours = Math.Round(overtimeHours, 2),
            ProductivityScore = Math.Round(productivityScore, 1)
        };
    }

    public async Task<IEnumerable<AttendanceRecordDto>> GetHistoryAsync(int employeeId, DateTime start, DateTime end)
    {
        var records = await _attendanceRepository.GetEmployeeHistoryAsync(employeeId, start, end);
        var dtos = records.Select(MapToDto).ToList();
        
        var grouped = dtos.GroupBy(d => d.CheckInTime.Date);
        foreach (var group in grouped)
        {
            TimeSpan total = TimeSpan.Zero;
            foreach (var r in group)
            {
                if (r.CheckOutTime.HasValue)
                {
                    total += (r.CheckOutTime.Value - r.CheckInTime);
                }
            }
            string totalStr = $"{(int)total.TotalHours:00}:{total.Minutes:00}:{total.Seconds:00}";
            foreach (var r in group)
            {
                r.DailyTotalTime = totalStr;
            }
        }

        return dtos;
    }

    public async Task<IEnumerable<AttendanceRecordDto>> GetTodayRecordsAsync(int currentUserId, string role)
    {
        var records = await _attendanceRepository.GetTodayRecordsAsync(Citrine.Shared.Utils.TimeHelper.GetIstTime());
        if (role == "Manager")
        {
            records = records.Where(r => r.Employee != null && r.Employee.ManagerId == currentUserId);
        }
        var dtos = records.Select(MapToDto).ToList();
        
        var grouped = dtos.GroupBy(d => new { d.EmployeeId, d.CheckInTime.Date });
        foreach (var group in grouped)
        {
            TimeSpan total = TimeSpan.Zero;
            foreach (var r in group)
            {
                if (r.CheckOutTime.HasValue)
                {
                    total += (r.CheckOutTime.Value - r.CheckInTime);
                }
            }
            string totalStr = $"{(int)total.TotalHours:00}:{total.Minutes:00}:{total.Seconds:00}";
            foreach (var r in group)
            {
                r.DailyTotalTime = totalStr;
            }
        }
        
        return dtos;
    }

    // Haversine formula to compute distance between two points in meters
    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        var d1 = lat1 * (Math.PI / 180.0);
        var num1 = lon1 * (Math.PI / 180.0);
        var d2 = lat2 * (Math.PI / 180.0);
        var num2 = lon2 * (Math.PI / 180.0) - num1;
        var d3 = Math.Pow(Math.Sin((d2 - d1) / 2.0), 2.0) + Math.Cos(d1) * Math.Cos(d2) * Math.Pow(Math.Sin(num2 / 2.0), 2.0);
        return 6371000.0 * (2.0 * Math.Atan2(Math.Sqrt(d3), Math.Sqrt(1.0 - d3)));
    }

    private async Task<string> ProcessSelfieAsync(int employeeId, string selfieBase64, string type, double? lat, double? lon, string? address)
    {
        if (string.IsNullOrEmpty(selfieBase64) || selfieBase64.StartsWith("/") || selfieBase64.StartsWith("http"))
            return selfieBase64;
            
        try
        {
            var base64Data = selfieBase64;
            if (base64Data.Contains(","))
                base64Data = base64Data.Substring(base64Data.IndexOf(",") + 1);
                
            byte[] bytes = Convert.FromBase64String(base64Data);
            
            // Draw Geotag Overlay using SkiaSharp
            using (var inputStream = new MemoryStream(bytes))
            using (var originalBitmap = SKBitmap.Decode(inputStream))
            {
                if (originalBitmap != null)
                {
                    var info = new SKImageInfo(originalBitmap.Width, originalBitmap.Height);
                    using (var surface = SKSurface.Create(info))
                    {
                        var canvas = surface.Canvas;
                        canvas.DrawBitmap(originalBitmap, 0, 0);

                        var timestamp = Citrine.Shared.Utils.TimeHelper.GetIstTime().ToString("dd/MM/yy hh:mm tt 'GMT'+05:30");
                        var latStr = lat?.ToString("F6");
                        var lonStr = lon?.ToString("F6");
                        var displayAddress = string.IsNullOrEmpty(address) ? "Unknown Location" : address;

                        // Reverse geocode if mobile app only sent lat/lon
                        if (displayAddress.StartsWith("Lat: ") && lat.HasValue && lon.HasValue)
                        {
                            try {
                                using var client = new System.Net.Http.HttpClient();
                                client.DefaultRequestHeaders.UserAgent.ParseAdd("Citrine/1.0");
                                var url = $"https://nominatim.openstreetmap.org/reverse?format=json&lat={lat.Value}&lon={lon.Value}";
                                var resp = client.GetAsync(url).GetAwaiter().GetResult();
                                if (resp.IsSuccessStatusCode)
                                {
                                    var json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                                    using var doc = System.Text.Json.JsonDocument.Parse(json);
                                    if (doc.RootElement.TryGetProperty("display_name", out var dn))
                                    {
                                        displayAddress = dn.GetString();
                                    }
                                }
                            } catch { }
                        }

                        var textLines = new List<string>();
                        
                        // Split address into multiple lines if it's too long
                        if (displayAddress != null)
                        {
                            var words = displayAddress.Split(", ");
                            string currentLine = "";
                            foreach(var word in words) {
                                if (currentLine.Length + word.Length > 40) {
                                    textLines.Add(currentLine);
                                    currentLine = word + ", ";
                                } else {
                                    currentLine += word + ", ";
                                }
                            }
                            if (!string.IsNullOrEmpty(currentLine)) textLines.Add(currentLine.TrimEnd(',', ' '));
                        }

                        if (lat != null && lon != null) {
                            textLines.Add($"Lat {latStr}°, Long {lonStr}°");
                        }
                        textLines.Add(timestamp);

                        // Calculate required height for background
                        float textLineHeight = Math.Max(18, originalBitmap.Width / 35f) * 1.3f;
                        int bgHeight = (int)((textLines.Count * textLineHeight) + 30);

                        // Draw background rectangle
                        using (var bgPaint = new SKPaint { Color = new SKColor(0, 0, 0, 180) })
                        {
                            canvas.DrawRect(0, originalBitmap.Height - bgHeight, originalBitmap.Width, bgHeight, bgPaint);
                        }

                        // Draw text
                        using (var textPaint = new SKPaint
                        {
                            Color = SKColors.White,
                            TextSize = Math.Max(18, originalBitmap.Width / 35f), // Responsive text size
                            IsAntialias = true,
                            Typeface = SKTypeface.Default
                        })
                        {
                            float y = originalBitmap.Height - bgHeight + textPaint.TextSize + 10;
                            foreach(var line in textLines) 
                            {
                                canvas.DrawText(line, 20, y, textPaint);
                                y += textLineHeight;
                            }
                        }

                        using (var image = surface.Snapshot())
                        using (var data = image.Encode(SKEncodedImageFormat.Jpeg, 85))
                        {
                            bytes = data.ToArray();
                        }
                    }
                }
            }
            
            var baseDir = Directory.GetCurrentDirectory();
            var wwwroot = Path.Combine(baseDir, "wwwroot");
            if (!Directory.Exists(wwwroot))
            {
                wwwroot = Path.Combine(baseDir, "src", "Citrine.API", "wwwroot");
            }
            var pathToSave = Path.Combine(wwwroot, "uploads", "attendance");
            if (!Directory.Exists(pathToSave))
                Directory.CreateDirectory(pathToSave);
                
            var fileName = $"emp_{employeeId}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{type}.jpg";
            var fullPath = Path.Combine(pathToSave, fileName);
            
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);
            
            return $"/uploads/attendance/{fileName}";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing selfie: {ex.Message}");
            return selfieBase64; // Fallback to raw base64 if saving fails
        }
    }

    private AttendanceRecordDto MapToDto(AttendanceRecord record)
    {
        return new AttendanceRecordDto
        {
            Id = record.Id,
            EmployeeId = record.EmployeeId,
            EmployeeName = record.Employee != null ? $"{record.Employee.FirstName} {record.Employee.LastName}" : "Unknown Employee",
            DepartmentName = record.Employee?.Department?.BranchName ?? "General",
            CheckInTime = record.CheckInTime,
            CheckOutTime = record.CheckOutTime,
            CheckInLatitude = record.CheckInLatitude,
            CheckInLongitude = record.CheckInLongitude,
            CheckOutLatitude = record.CheckOutLatitude,
            CheckOutLongitude = record.CheckOutLongitude,
            CheckInAddress = record.CheckInAddress,
            CheckOutAddress = record.CheckOutAddress,
            CheckInSelfieUrl = record.CheckInSelfieUrl,
            CheckOutSelfieUrl = record.CheckOutSelfieUrl,
            Status = record.Status.ToString(),
            DeviceInfo = record.DeviceInfo,
            IsFakeGpsDetected = record.IsFakeGpsDetected,
            DistanceFromOfficeInMeters = record.DistanceFromOfficeInMeters
        };
    }
}
