using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public class LocationService : ILocationService
{
    private readonly ILocationLogRepository _locationRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public LocationService(
        ILocationLogRepository locationRepository,
        IEmployeeRepository employeeRepository)
    {
        _locationRepository = locationRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<LocationLogDto?> LogLocationAsync(int employeeId, LocationPublishDto request)
    {
        var employee = await _employeeRepository.GetByIdAsync(employeeId);
        if (employee == null) return null;

        var log = new LocationLog
        {
            EmployeeId = employeeId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RecordedAt = Citrine.Shared.Utils.TimeHelper.GetIstTime(),
            BatteryLevel = request.BatteryLevel,
            Speed = request.Speed,
            IsIdle = request.IsIdle,
            Provider = "GPS"
        };

        await _locationRepository.AddAsync(log);

        return new LocationLogDto
        {
            Id = log.Id,
            EmployeeId = log.EmployeeId,
            Latitude = log.Latitude,
            Longitude = log.Longitude,
            RecordedAt = log.RecordedAt,
            BatteryLevel = log.BatteryLevel,
            Speed = log.Speed,
            IsIdle = log.IsIdle
        };
    }

    public async Task<IEnumerable<LocationLogDto>> GetRouteHistoryAsync(int employeeId, DateTime start, DateTime end)
    {
        var logs = await _locationRepository.GetRouteHistoryAsync(employeeId, start, end);
        return logs.Select(l => new LocationLogDto
        {
            Id = l.Id,
            EmployeeId = l.EmployeeId,
            Latitude = l.Latitude,
            Longitude = l.Longitude,
            RecordedAt = l.RecordedAt,
            BatteryLevel = l.BatteryLevel,
            Speed = l.Speed,
            IsIdle = l.IsIdle
        });
    }

    public async Task<LocationLogDto?> GetLatestLocationAsync(int employeeId)
    {
        var log = await _locationRepository.GetLatestLocationAsync(employeeId);
        if (log == null) return null;

        return new LocationLogDto
        {
            Id = log.Id,
            EmployeeId = log.EmployeeId,
            Latitude = log.Latitude,
            Longitude = log.Longitude,
            RecordedAt = log.RecordedAt,
            BatteryLevel = log.BatteryLevel,
            Speed = log.Speed,
            IsIdle = log.IsIdle
        };
    }
}
