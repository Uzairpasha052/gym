using backend.Authorization;
using backend.DTO.CashIn;
using backend.DTO.CashOut;
using backend.DTOs.Pagination;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/cashFlow")]
[ApiController]
//[Authorize]
public class CashFlowController : ControllerBase
{
    private readonly ICashService _cashService;

    public  CashFlowController(ICashService cashService)
    {
        _cashService = cashService;
    }

    [SidebarAuthorize("/cash/in")]
    [HttpPost("cashin")]
    public async Task<IActionResult> CreateCashIn(
        [FromBody] CashInDto dto)
    {
        var result = await _cashService.CashInAsync(dto);

        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(new
        {
            message = result.Message
        });
    }

    [SidebarAuthorize("/cash/in")]
    [HttpGet("cashin")]
    public async Task<IActionResult> GetAllCashIn(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] PaginationRequest request)
    {
        var result = await _cashService.GetAllCashInAsync(request, year, month);
        return Ok(result);
    }


    [SidebarAuthorize("/cash/out")]
    [HttpPost("cashout")]
    public async Task<IActionResult> CreateCashOut(
        [FromBody] CashOutDto dto)
    {
        var result = await _cashService.CashOutAsync(dto);

        if (!result)
        {
            return BadRequest(new
            {
                message = "Unable to save cash out."
            });
        }

        return Ok(new
        {
            message = "Cash out saved successfully."
        });
    }

    [SidebarAuthorize("/cash/out")]
    [HttpGet("cashout")]
    public async Task<IActionResult> GetAllCashOut(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] PaginationRequest request)
    {
        var result = await _cashService.GetAllCashOutAsync(request, year, month);
        return Ok(result);
    }

}
