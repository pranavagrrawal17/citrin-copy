using System;

namespace Citrine.Shared.Models;

public class HolidayDto
{
    public int Id { get; set; }
    public DateTime HolidayDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
