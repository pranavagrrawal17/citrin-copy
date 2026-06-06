using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;

namespace Citrine.Infrastructure.Data;

public class CitrineDbContext : DbContext
{
    public CitrineDbContext(DbContextOptions<CitrineDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<LocationLog> LocationLogs => Set<LocationLog>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<EmployeeLeaveBalance> EmployeeLeaveBalances => Set<EmployeeLeaveBalance>();
    public DbSet<Holiday> tblHolidays => Set<Holiday>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Role> Roles => Set<Role>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // modelBuilder.HasDefaultSchema("citrine"); // Removed to use dbo/legacy tables
        // Apply soft delete query filter to all BaseEntity derived types
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                var property = System.Linq.Expressions.Expression.Property(parameter, "IsDeleted");
                var falseConstant = System.Linq.Expressions.Expression.Constant(false);
                var body = System.Linq.Expressions.Expression.Equal(property, falseConstant);
                var lambda = System.Linq.Expressions.Expression.Lambda(body, parameter);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }

        // Configure Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(e => e.Id);
        });

        // Configure Department
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("tblBranches");
            entity.HasKey(e => e.Id);
        });

        // Configure Employee
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("tblUsersRegistration");
            entity.HasKey(e => e.UsersRegistrationId);
            entity.Ignore(e => e.Id);
            entity.Ignore(e => e.PasswordHash);
            entity.Ignore(e => e.Role);
            
            // Map legacy columns if needed, usually EF core maps by property name
            entity.HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.BranchId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.RoleEntity)
                .WithMany()
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure AttendanceRecord (Kept in default schema or citrine if needed, but since we removed HasDefaultSchema, it will go to dbo)
        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Employee)
                .WithMany(emp => emp.AttendanceRecords)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure LocationLog
        modelBuilder.Entity<LocationLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Ignore(e => e.IsIdle);
            entity.Ignore(e => e.Provider);
            entity.Ignore(e => e.Speed);
            entity.HasOne(e => e.Employee)
                .WithMany(emp => emp.LocationLogs)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.EmployeeId, e.RecordedAt });
        });

        // Configure LeaveRequest
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("tblLeaves");
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Employee)
                .WithMany(emp => emp.LeaveRequests)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure EmployeeLeaveBalance
        modelBuilder.Entity<EmployeeLeaveBalance>(entity =>
        {
            entity.ToTable("tblLeaveBalance");
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Employee)
                .WithMany(emp => emp.LeaveBalances)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<BaseEntity>().ToList();

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                continue;

            // Handle Soft Delete
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.ModifiedAt = Citrine.Domain.Utils.TimeHelper.GetIstTime();
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
