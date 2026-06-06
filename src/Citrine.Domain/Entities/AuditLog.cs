using System;

namespace Citrine.Domain.Entities;

public class AuditLog : BaseEntity
{
    public string EntityName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty; // Create, Update, Delete
    public string? Changes { get; set; } // JSON serialized changes
    public string? UserId { get; set; }
}
