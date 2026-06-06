using System.Threading.Tasks;

namespace Citrine.Mobile.Services;

public interface ILocationTrackerService
{
    bool IsTracking { get; }
    Task StartTrackingAsync();
    Task StopTrackingAsync();
}
