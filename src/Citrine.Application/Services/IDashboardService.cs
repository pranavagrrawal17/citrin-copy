using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public interface IDashboardService
{
    Task<DashboardStatsDto> GetAdminStatsAsync();
}
