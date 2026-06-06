using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Citrine.Domain.Entities;
using Citrine.Infrastructure.Data;
using Citrine.Infrastructure.Repositories;

class Program
{
    static async Task Main()
    {
        var services = new ServiceCollection();
        services.AddDbContext<CitrineDbContext>(options =>
            options.UseSqlServer("Server=103.174.103.61,5320;Database=ERP;User ID=sa;Password=cQE5@yT8vds#K6y;TrustServerCertificate=True;"));
        
        var provider = services.BuildServiceProvider();
        var context = provider.GetRequiredService<CitrineDbContext>();
        var repo = new EmployeeRepository(context);

        var emp = new Employee
        {
            FirstName = "TestEF",
            LastName = "UserEF",
            Email = $"testef_{Guid.NewGuid().ToString().Substring(0, 8)}@test.com",
            PasswordHash = "hash"
        };
        try
        {
            await repo.AddEmployeeWithLegacySyncAsync(emp, "rawpass");
            Console.WriteLine("Success via Repository!");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Failed via Repository: " + ex.Message);
            Console.WriteLine(ex.ToString());
        }
    }
}
