using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;
using Citrine.Domain.Interfaces;
using Citrine.Infrastructure.Data;

namespace Citrine.Infrastructure.Repositories;

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(CitrineDbContext context) : base(context)
    {
    }

    public async Task<Employee?> GetByUsernameAsync(string username)
    {
        var lowered = username?.ToLower();
        return await _context.Employees
            .Include(e => e.Department)
            .Include(e => e.RoleEntity)
            .FirstOrDefaultAsync(e => (e.Username != null && e.Username.ToLower() == lowered) || (e.Email != null && e.Email.ToLower() == lowered));
    }

    public async Task<Employee?> GetByIdWithBalanceAsync(int id)
    {
        return await _context.Employees
            .Include(e => e.LeaveBalances)
            .Include(e => e.Department)
            .Include(e => e.RoleEntity)
            .FirstOrDefaultAsync(e => e.UsersRegistrationId == id);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.Employees.AnyAsync(e => e.Email == email);
    }

    public async Task<System.Collections.Generic.IEnumerable<Employee>> GetAllWithBalancesAsync()
    {
        return await _context.Employees
            .Include(e => e.LeaveBalances)
            .ToListAsync();
    }

    public async Task<Employee?> GetByRfidAsync(string rfidCardId)
    {
        return await _context.Employees
            .Include(e => e.Department)
            .Include(e => e.RoleEntity)
            .FirstOrDefaultAsync(e => e.RfidCardId == rfidCardId);
    }

    public async Task AddEmployeeWithLegacySyncAsync(Employee employee, string rawPassword)
    {
        // Since Employee is now natively mapped to tblUsersRegistration, 
        // we can simply use standard EF Core instead of manual SQL sync.
        employee.Password = rawPassword; // Assuming Password is the plain text field or mapped field
        employee.CreatedDate = Citrine.Shared.Utils.TimeHelper.GetIstTime();
        employee.IsActive = true;
        
        await _context.Employees.AddAsync(employee);
        await _context.SaveChangesAsync();
    }

    // Override generic methods if they rely on "Id" property since we changed PK to "UsersRegistrationId"
    public override async Task<Employee?> GetByIdAsync(int id)
    {
        return await _context.Employees
            .Include(e => e.Department)
            .Include(e => e.RoleEntity)
            .FirstOrDefaultAsync(e => e.UsersRegistrationId == id);
    }

    public override async Task<IEnumerable<Employee>> GetAllAsync()
    {
        return await _context.Employees
            .Include(e => e.Department)
            .Include(e => e.RoleEntity)
            .ToListAsync();
    }
}
