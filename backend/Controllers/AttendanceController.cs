using backend.Authorization;
using backend.DTO.Attendance;
using backend.DTOs.Pagination;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/attendance")]
[ApiController]
//[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;

    public AttendanceController(IAttendanceService attendanceService)
    {
        _attendanceService = attendanceService;
    }

    // Load today's attendance page
    [SidebarAuthorize("/take-attendance")]
    [HttpGet("today")]
    public async Task<IActionResult> GetTodayAttendance([FromQuery] PaginationRequest request)
    {
        var result = await _attendanceService.GetTodayAttendanceAsync(request);

        return Ok(result);
    }

    // Save today's attendance
    [SidebarAuthorize("/take-attendance")]
    [HttpPost("save")]
    public async Task<IActionResult> SaveAttendance([FromBody] List<MarkAttendanceDto> dto)
    {
        var result = await _attendanceService.SaveAttendanceAsync(dto);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }


    // Attendance history for a calendar month (defaults to current month)
    [SidebarAuthorize("/attendance")]
    [HttpGet("history")]
    public async Task<IActionResult> GetAttendanceHistory(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] PaginationRequest request)
    {
        var result = await _attendanceService.GetAttendanceHistoryAsync(request, year, month);

        return Ok(result);
    }

    [SidebarAuthorize("/attendance")]
    [HttpGet("history/summary")]
    public async Task<IActionResult> GetAttendanceSummary(
        [FromQuery] string playerName,
        [FromQuery] int? year,
        [FromQuery] int? month)
    {
        if (string.IsNullOrWhiteSpace(playerName)) return BadRequest(new { message = "Player name is required." });
        if (month is < 1 or > 12) return BadRequest(new { message = "Month must be between 1 and 12." });
        var result = await _attendanceService.GetPlayerAttendanceSummaryAsync(playerName, year, month);
        return result is null ? NotFound() : Ok(result);
    }

    // Individual player attendance history
    [SidebarAuthorize("/attendance")]
    [HttpGet("player/{playerId}")]
    public async Task<IActionResult> GetPlayerAttendanceHistory(int playerId)
    {
        var result = await _attendanceService.GetPlayerAttendanceHistoryAsync(playerId);

        return Ok(result);
    }

    // Update attendance (Admin only)
    //[Authorize(Roles = "Admin")]
    [SidebarAuthorize("/attendance")]
    [HttpPut("update/{id}")]
    public async Task<IActionResult> UpdateAttendance(
        int id, [FromBody] UpdateAttendanceDto dto)
    {
        var result = await _attendanceService.UpdateAttendanceAsync(id, dto);

        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

}
