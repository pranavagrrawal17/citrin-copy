using System.Threading.Tasks;
using Citrine.Infrastructure.Data;
using Citrine.Domain.Entities;
using System.Linq;
using System;

namespace Citrine.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(CitrineDbContext context)
    {
        var sql = @"
            IF OBJECT_ID('LocationLogs', 'U') IS NOT NULL DROP TABLE LocationLogs;
            IF OBJECT_ID('AttendanceRecords', 'U') IS NOT NULL DROP TABLE AttendanceRecords;

            CREATE TABLE AttendanceRecords (
                Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                EmployeeId int NOT NULL,
                EmployeeName nvarchar(max) NULL,
                EmployeeEmail nvarchar(max) NULL,
                CheckInTime datetime2 NOT NULL,
                CheckOutTime datetime2 NULL,
                CheckInLatitude float NOT NULL,
                CheckInLongitude float NOT NULL,
                CheckOutLatitude float NULL,
                CheckOutLongitude float NULL,
                CheckInAddress nvarchar(max) NULL,
                CheckOutAddress nvarchar(max) NULL,
                CheckInSelfieUrl nvarchar(max) NULL,
                CheckOutSelfieUrl nvarchar(max) NULL,
                Status int NOT NULL,
                DeviceInfo nvarchar(max) NULL,
                IsFakeGpsDetected bit NOT NULL,
                IsAutoCheckout bit NOT NULL,
                DistanceFromOfficeInMeters float NOT NULL,
                CreatedAt datetime2 NOT NULL,
                CreatedBy nvarchar(max) NULL,
                ModifiedAt datetime2 NULL,
                ModifiedBy nvarchar(max) NULL,
                IsDeleted bit NOT NULL
            );

            CREATE TABLE LocationLogs (
                Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                EmployeeId int NOT NULL,
                Latitude float NOT NULL,
                Longitude float NOT NULL,
                AccuracyInMeters float NOT NULL,
                RecordedAt datetime2 NOT NULL,
                IsMockLocation bit NOT NULL,
                BatteryLevel float NULL,
                DeviceInfo nvarchar(max) NULL,
                CreatedAt datetime2 NOT NULL,
                CreatedBy nvarchar(max) NULL,
                ModifiedAt datetime2 NULL,
                ModifiedBy nvarchar(max) NULL,
                IsDeleted bit NOT NULL
            );
        ";
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(context.Database, sql);

        // Ensure admin users have correct credentials
        var admins = context.Employees.Where(e => e.Email == "admin@citrine.com" || e.Username == "admin").ToList();
        if (admins.Count == 0)
        {
            var citrineAdmin = new Employee
            {
                Email = "admin@citrine.com",
                Username = "admin",
                Password = "Admin@123",
                FirstName = "Admin",
                LastName = "User",
                Role = Citrine.Domain.Enums.EmployeeRole.Admin,
                RoleId = 3,
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            };
            context.Employees.Add(citrineAdmin);
        }
        else
        {
            foreach (var admin in admins)
            {
                admin.Password = "Admin@123";
                admin.Username = "admin"; // Force username
                admin.Role = Citrine.Domain.Enums.EmployeeRole.Admin;
                admin.RoleId = 3;
                context.Employees.Update(admin);
            }
        }
        await context.SaveChangesAsync();
        Console.WriteLine("\n[*] Updated all admin accounts password to Admin@123!\n");
    }
}
