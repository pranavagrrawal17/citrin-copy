using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public interface ILocationService
{
    Task<LocationLogDto?> LogLocationAsync(int employeeId, LocationPublishDto request);
    Task<IEnumerable<LocationLogDto>> GetRouteHistoryAsync(int employeeId, DateTime start, DateTime end);
    Task<LocationLogDto?> GetLatestLocationAsync(int employeeId);
}
