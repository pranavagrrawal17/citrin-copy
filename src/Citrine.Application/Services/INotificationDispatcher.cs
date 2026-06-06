using System.Threading.Tasks;

namespace Citrine.Application.Services;

public interface INotificationDispatcher
{
    Task DispatchToUserAsync(int employeeId, string title, string message);
    Task DispatchToAllAsync(string title, string message);
}
