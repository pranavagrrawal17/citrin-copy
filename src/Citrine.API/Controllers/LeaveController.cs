using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Citrine.Application.Services;
using Citrine.Shared.Models;

namespace Citrine.API.Controllers;

[Authorize]
public class LeaveController : BaseApiController
{
    private readonly ILeaveService _leaveService;

    public LeaveController(ILeaveService leaveService)
    {
        _leaveService = leaveService;
    }

    [HttpPost("apply")]
    public async Task<IActionResult> ApplyLeave([FromBody] ApplyLeaveRequest request)
    {
        try
        {
            var result = await _leaveService.ApplyLeaveAsync(CurrentUserId, request);
            if (result == null)
                return BadRequest(new { message = "Failed to apply leave." });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("action")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> ApproveOrRejectLeave([FromBody] ApproveLeaveRequest request)
    {
        try
        {
            var result = await _leaveService.ApproveOrRejectLeaveAsync(CurrentUserId, request);
            if (result == null)
                return NotFound(new { message = "Leave request not found." });

            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("my-leaves")]
    public async Task<IActionResult> GetMyLeaves()
    {
        var leaves = await _leaveService.GetEmployeeLeavesAsync(CurrentUserId);
        return Ok(leaves);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelLeave(int id)
    {
        try
        {
            var result = await _leaveService.CancelLeaveAsync(CurrentUserId, id);
            if (!result)
                return BadRequest(new { message = "Cannot cancel this leave. It may already be approved or rejected." });

            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("employee/{id}/history")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetEmployeeLeaveHistory(int id)
    {
        // In a real app we would verify this Manager manages this employee ID
        var leaves = await _leaveService.GetEmployeeLeavesAsync(id);
        return Ok(leaves);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> GetPendingLeaves()
    {
        if (User.IsInRole("Manager"))
        {
            var leaves = await _leaveService.GetManagerPendingLeavesAsync(CurrentUserId);
            return Ok(leaves);
        }
        else
        {
            var leaves = await _leaveService.GetPendingLeavesAsync();
            return Ok(leaves);
        }
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllLeaves()
    {
        var leaves = await _leaveService.GetAllLeavesAsync();
        return Ok(leaves);
    }

    [HttpGet("calendar")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> GetLeaveCalendar([FromQuery] int year, [FromQuery] int month)
    {
        if (year == 0 || month == 0)
        {
            var now = Citrine.Shared.Utils.TimeHelper.GetIstTime();
            year = now.Year;
            month = now.Month;
        }

        var leaves = await _leaveService.GetCalendarAsync(year, month);
        return Ok(leaves);
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetLeaveTypes()
    {
        var types = await _leaveService.GetLeaveTypesAsync();
        return Ok(types);
    }
}
