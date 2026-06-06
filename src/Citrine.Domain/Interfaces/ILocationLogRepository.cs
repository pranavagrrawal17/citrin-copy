using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Citrine.Domain.Entities;

namespace Citrine.Domain.Interfaces;

public interface ILocationLogRepository : IRepository<LocationLog>
{
    Task<IEnumerable<LocationLog>> GetRouteHistoryAsync(int employeeId, DateTime start, DateTime end);
    Task<LocationLog?> GetLatestLocationAsync(int employeeId);
}
