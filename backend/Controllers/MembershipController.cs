
using backend.Authorization;
using backend.DTOs.Membership;
using backend.DTOs.Pagination;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/membership")]
[ApiController]
//[Authorize]
public class MembershipController : ControllerBase
{
    private readonly IMembershipService _membershipService;

    public MembershipController(IMembershipService membershipService)
    {
        _membershipService = membershipService;
    }

    [SidebarAuthorize("/membership")]
    [HttpPost("purchase")]
    public async Task<IActionResult> PurchaseMembership(
        [FromBody] CreateMembershipDto dto)
    {
        try
        {
            var result =
                await _membershipService.PurchaseMembershipAsync(dto);

            return Ok(new
            {
                message = "Membership purchased successfully.",
                data = result
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [SidebarAuthorize("/membership")]
    [HttpGet("player/{playerId:int}")]
    public async Task<IActionResult> GetPlayerMemberships(
        int playerId, [FromQuery] PaginationRequest request)
    {
        var result =
            await _membershipService.GetPlayerMembershipsAsync(playerId, request);

        return Ok(result);
    }

    [SidebarAuthorize("/membership")]
    [HttpGet("all_memberships")]
    public async Task<IActionResult> GetAllMemberShipAsync([FromQuery] PaginationRequest request)
    {
        var memberships = await _membershipService.GetAllMemberShipAsync(request);
        return Ok(memberships);
    }

    [SidebarAuthorize("/expiring-members")]
    [HttpGet("expiring")]
    public async Task<IActionResult> GetExpiringMembers([FromQuery] int days = 7, [FromQuery] PaginationRequest? request = null)
    {
        var result = await _membershipService.GetExpiringMembersAsync(days, request ?? new PaginationRequest());
        return Ok(result);
    }

    [SidebarAuthorize("/membership")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> CancelMembership(int id)
    {
        var cancelled = await _membershipService.DeleteMembershipAsync(id);
        return cancelled
            ? NoContent()
            : NotFound(new { message = "Membership not found or already cancelled." });
    }
}
