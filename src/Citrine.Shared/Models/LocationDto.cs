using System;

namespace Citrine.Shared.Models;

public class LocationPublishDto
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Speed { get; set; }
    public double? BatteryLevel { get; set; }
    public bool IsIdle { get; set; }
    public bool IsMockLocation { get; set; }
    public DateTime Timestamp { get; set; } = Citrine.Shared.Utils.TimeHelper.GetIstTime();

    public string CoordinatesDisplay => $"Lat: {Latitude:F4}, Lon: {Longitude:F4}";
    public string SpeedDisplay => Speed.HasValue ? $"{Speed.Value * 3.6:F1} km/h" : "0 km/h";
    public string BatteryDisplay => BatteryLevel.HasValue ? $"🔋 {BatteryLevel.Value * 100:F0}%" : "🔋 --%";
    public string TimeDisplay => $"Signal: {Timestamp:T}";
}

public class LocationLogDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime RecordedAt { get; set; }
    public double? BatteryLevel { get; set; }
    public double? Speed { get; set; }
    public bool IsIdle { get; set; }
    public bool IsMockLocation { get; set; }
}
