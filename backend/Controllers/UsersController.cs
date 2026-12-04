using backend.Authorization;
//using Microsoft.AspNetCore.Identity.Data;
using backend.DTOs;
using backend.DTOs.Pagination;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

// [Authorize]
[ApiController]
[Route("api/users")]
[SidebarAuthorize("/users")]

public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;        
    }

    //get Users 
    //[Authorize]
    [HttpGet("allUsers")]
    public async Task<IActionResult> GetAllUsers([FromQuery] PaginationRequest request)
    {
        var users = await _userService.GetAllUsersAsync(request);

        return Ok(users);
    }

    //delete User
    //[Authorize]
    [HttpDelete("deleteUser/{id}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        try
        {
            var result = await _userService.DeleteUser(id);

            if(!result)
                return NotFound();
        
            return NoContent();
        }
        catch(InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    //Update User
    [HttpPut("updateUser/{id}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
    {
        backend.DTOs.UserDto? user;
        try 
        {
            user = await _userService.UpdateUser(id, dto);

            if (user == null)
                return NotFound();

            return Ok(user);

        }
        catch (ArgumentException ex) 
        {
            return BadRequest(new { message = ex.Message }); 
        }
        catch(InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        
    }

}
