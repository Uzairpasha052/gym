using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace backend.Authorization;

public class SidebarMenuAuthorizationHandler : AuthorizationHandler<SidebarMenuRequirement>
{

    private readonly AppDbContext _context;

    public SidebarMenuAuthorizationHandler(AppDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SidebarMenuRequirement requirement)
    {

        // Get logged-in user ID from JWT
        var userIdClaim =
            context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("userId")?.Value
            ?? context.User.FindFirst("sub")?.Value;

        if (!int.TryParse(userIdClaim, out int userId))
            return;

        // Get user's role
        var userAccess = await _context.Users
            .AsNoTracking()
            .Where(u =>
                u.Id == userId &&
                u.IsActive &&
                !u.IsDeleted &&
                u.Role.IsActive &&
                !u.Role.IsDeleted)
            .Select(u => new { u.RoleId })
            .FirstOrDefaultAsync();

        if (userAccess == null)
            return;

        var routes = requirement.Routes
            .Select(route => route.Trim().TrimEnd('/'))
            .Where(route => !string.IsNullOrWhiteSpace(route))
            .Select(route => route.StartsWith('/') ? route : $"/{route}")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (routes.Length == 0) return;

        // Find matching active sidebar pages. One matching grant is sufficient.
        var sidebarMenuIds = await _context.SidebarMenus
            .AsNoTracking()
            .Where(m =>
                routes.Contains(m.Route) &&
                m.IsActive &&
                !m.IsDeleted)
            .Select(m => m.Id)
            .ToListAsync();

        if (sidebarMenuIds.Count == 0)
            return;

        // Check role-level access
        var hasRoleAccess = await _context.RoleSidebarMenus
            .AsNoTracking()
            .AnyAsync(x =>
                x.RoleId == userAccess.RoleId &&
                x.Role.IsActive &&
                !x.Role.IsDeleted &&
                sidebarMenuIds.Contains(x.SidebarMenuId));

        // Check individual user-level access
        var hasUserAccess = await _context.UserSidebarMenus
            .AsNoTracking()
            .AnyAsync(x =>
                x.UserId == userId &&
                x.User.IsActive &&
                !x.User.IsDeleted &&
                sidebarMenuIds.Contains(x.SidebarMenuId));

        // Either assignment grants access
        if (hasRoleAccess || hasUserAccess)
        {
            context.Succeed(requirement);
        }

    }
}
