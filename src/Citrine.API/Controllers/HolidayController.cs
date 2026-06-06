using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Citrine.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using System.Linq;

namespace Citrine.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HolidayController : ControllerBase
{
    private readonly CitrineDbContext _context;

    public HolidayController(CitrineDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetHolidays()
    {
        var holidays = await _context.tblHolidays
            .Where(h => h.IsActive)
            .OrderBy(h => h.HolidayDate)
            .ToListAsync();
            
        return Ok(holidays);
    }
}
