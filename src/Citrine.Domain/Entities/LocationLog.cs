using System;

namespace Citrine.Domain.Entities;

public class LocationLog : BaseEntity
{
    public int EmployeeId { get; set; }
    public virtual Employee Employee { get; set; } = null!;

    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime RecordedAt { get; set; } = Citrine.Domain.Utils.TimeHelper.GetIstTime();
    public double? BatteryLevel { get; set; }
    public double? Speed { get; set; }
    public bool IsIdle { get; set; }
    public bool IsMockLocation { get; set; }
    public string? Provider { get; set; } // gps, network, etc.
}
