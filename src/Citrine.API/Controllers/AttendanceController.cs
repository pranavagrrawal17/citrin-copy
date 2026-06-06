using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Citrine.Application.Services;
using Citrine.Shared.Models;

namespace Citrine.API.Controllers;

[Authorize]
public class AttendanceController : BaseApiController
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActiveRecord()
    {
        var record = await _attendanceService.GetActiveRecordAsync(CurrentUserId);
        if (record == null)
            return NotFound(new { message = "No active check-in found." });

        return Ok(record);
    }

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
    {
        try
        {
            var result = await _attendanceService.CheckInAsync(CurrentUserId, request);
            if (result == null)
                return BadRequest(new { message = "Check-in failed. Employee record not found." });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest request)
    {
        try
        {
            var result = await _attendanceService.CheckOutAsync(CurrentUserId, request);
            if (result == null)
                return BadRequest(new { message = "Check-out failed." });

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
    {
        if (startDate == default) startDate = Citrine.Shared.Utils.TimeHelper.GetIstTime().AddDays(-30);
        if (endDate == default) endDate = Citrine.Shared.Utils.TimeHelper.GetIstTime();

        var history = await _attendanceService.GetHistoryAsync(CurrentUserId, startDate, endDate);
        return Ok(history);
    }

    [HttpGet("stats/duration")]
    public async Task<IActionResult> GetDurationStats()
    {
        var stats = await _attendanceService.GetEmployeeDurationStatsAsync(CurrentUserId);
        return Ok(stats);
    }

    [HttpGet("today")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> GetTodayRecords()
    {
        var records = await _attendanceService.GetTodayRecordsAsync(CurrentUserId, CurrentUserRole);
        return Ok(records);
    }

    [HttpGet("employee/{id}/history")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> GetEmployeeHistory(int id, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
    {
        if (startDate == default) startDate = Citrine.Shared.Utils.TimeHelper.GetIstTime().AddDays(-30);
        if (endDate == default) endDate = Citrine.Shared.Utils.TimeHelper.GetIstTime();

        // In a real app we would verify this Manager manages this employee ID
        var history = await _attendanceService.GetHistoryAsync(id, startDate, endDate);
        return Ok(history);
    }
}
