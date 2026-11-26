using backend.Authorization;
using backend.DTOs.Roles;
using backend.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/roles")]
public class RolesController : ControllerBase
{
    private readonly IRoleService _service;
    public RolesController(IRoleService service) => _service = service;

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    // The Users page needs active roles to populate user assignment forms.
    [SidebarAuthorize("/users")]
    [HttpGet("user-options")]
    public async Task<IActionResult> GetUserOptions() =>
        Ok((await _service.GetAllAsync()).Where(role => role.IsActive));

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveRoleDto dto)
    {
        try
        {
            var role = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetAll), new { id = role.Id }, role);
        }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SaveRoleDto dto)
    {
        try
        {
            var role = await _service.UpdateAsync(id, dto);
            return role is null ? NotFound() : Ok(role);
        }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try { return await _service.DeleteAsync(id) ? NoContent() : NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}
