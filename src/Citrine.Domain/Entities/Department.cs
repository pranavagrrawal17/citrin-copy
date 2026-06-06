using System;
using System.Collections.Generic;

namespace Citrine.Domain.Entities;

public class Department
{
    public int Id { get; set; }
    public string? BranchName { get; set; }
    public string? Group { get; set; }
    public string? Location { get; set; }
    public string? UcsNo { get; set; }
    public string? BranchHeadName { get; set; }
    public string? BranchHeadContact { get; set; }
    public int? CreatedBy { get; set; }
    public int? EditedBy { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? EditedDate { get; set; }
    public bool? IsActive { get; set; }
    public int? CompanyId { get; set; }
    public string? Regional { get; set; }
    public string? State { get; set; }
    public string? District { get; set; }
    public string? Phase { get; set; }

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
