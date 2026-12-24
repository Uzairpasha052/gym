using backend.Authorization;
using backend.DTOs;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _userService;

    public AuthController(IAuthService userService)
    {
        _userService = userService;
    }

    //Register
    [Authorize(Roles = "Admin")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto request)
    {
        bool created;
        try
        {
            created = await _userService.Register(request);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        if (!created)
        {
            return BadRequest(new
            {
                message = "The email already exists or the selected role is invalid."
            });
        }

        return Ok(new
        {
            success = true,
            message = "User Registered."
        });
    }


    //Login
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        var user = await _userService.ValidateLogin(request);

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid Email or Password"
            });
        }

        return Ok(user);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(id, out var userId)) return Unauthorized();
        try
        {
            var changed = await _userService.ChangePassword(userId, request);
            return changed ? Ok(new { message = "Password changed successfully." }) : NotFound();
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("users/{userId:int}/password")]
    public async Task<IActionResult> SetUserPassword(int userId, [FromBody] SetUserPasswordDto request)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(id, out var adminId)) return Unauthorized();
        var changed = await _userService.SetUserPassword(adminId, userId, request);
        return changed ? Ok(new { message = "User password updated successfully." }) : NotFound();
    }

}
