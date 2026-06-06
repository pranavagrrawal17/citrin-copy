using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Citrine.Domain.Entities;

[Table("tblHolidays")]
public class Holiday
{
    [Key]
    public int Id { get; set; }
    public DateTime HolidayDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsRecurring { get; set; }
    public bool IsActive { get; set; }
}
