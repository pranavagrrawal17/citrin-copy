using Microsoft.EntityFrameworkCore;
using Citrine.Domain.Entities;

namespace Citrine.Infrastructure.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options)
    {
    }

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired();
            entity.Property(n => n.Message).IsRequired();
            // Since it's a separate DB, we do not configure relationships to Employee.
            // EmployeeId is just a Guid here.
        });
    }
}
