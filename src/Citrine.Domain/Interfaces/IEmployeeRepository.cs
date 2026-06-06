using System.Threading.Tasks;
using Citrine.Domain.Entities;

namespace Citrine.Domain.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByUsernameAsync(string username);
    Task<bool> EmailExistsAsync(string email);
    Task<Employee?> GetByRfidAsync(string rfidCardId);
    Task<Employee?> GetByIdWithBalanceAsync(int id);
    Task<IEnumerable<Employee>> GetAllWithBalancesAsync();
    Task AddEmployeeWithLegacySyncAsync(Employee employee, string rawPassword);
}
