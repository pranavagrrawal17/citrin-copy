using System;

namespace Citrine.Domain.Entities;

public abstract class BaseEntity
{
    public int Id { get; set; } 
    public DateTime CreatedAt { get; set; } = Citrine.Domain.Utils.TimeHelper.GetIstTime();
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; } = false;
}
