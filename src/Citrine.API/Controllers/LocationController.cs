using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Citrine.Application.Services;
using Citrine.Shared.Models;

namespace Citrine.API.Controllers;

[Authorize]
public class LocationController : BaseApiController
{
    private readonly ILocationService _locationService;

    public LocationController(ILocationService locationService)
    {
        _locationService = locationService;
    }

    [HttpPost]
    public async Task<IActionResult> LogLocation([FromBody] LocationPublishDto request)
    {
        var result = await _locationService.LogLocationAsync(CurrentUserId, request);
        if (result == null)
            return BadRequest(new { message = "Failed to log location." });

        return Ok(result);
    }

    [HttpGet("history/{employeeId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetRouteHistory(int employeeId, [FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        if (start == default) start = Citrine.Shared.Utils.TimeHelper.GetIstTime().AddHours(-8);
        if (end == default) end = Citrine.Shared.Utils.TimeHelper.GetIstTime();

        var history = await _locationService.GetRouteHistoryAsync(employeeId, start, end);
        return Ok(history);
    }

    [HttpGet("latest/{employeeId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetLatestLocation(int employeeId)
    {
        var location = await _locationService.GetLatestLocationAsync(employeeId);
        if (location == null)
            return NotFound(new { message = "No location history found for this employee." });

        return Ok(location);
    }
}
