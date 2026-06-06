using System.Threading.Tasks;
using Citrine.Shared.Models;

namespace Citrine.Application.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
    Task<bool> RegisterAsync(RegisterRequest request);
    Task<EmployeeDto> GetEmployeeProfileAsync(int employeeId);
}
