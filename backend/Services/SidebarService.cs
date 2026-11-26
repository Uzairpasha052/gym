
using backend.DTOs.SideBar;
using backend.Helper;
using backend.Interface;
using backend.Interfaces;
using backend.Models;
using backend.Repo_Interface;
using System.Text.Json;

namespace backend.Service;

public class SidebarService : ISidebarService
{
    private readonly ISidebarRepository _repository;
    private readonly CurrentUserService _userService;
    private readonly IAuditLogService _auditLog;

    public SidebarService(
        ISidebarRepository sidebarRepository,
        CurrentUserService userService,
        IAuditLogService auditLog)
    {
        _repository = sidebarRepository;
        _userService = userService;
        _auditLog = auditLog;
    }

    public async Task<List<SidebarGroupDto>> GetParentMenusAsync(int roleId)
    {
        var menus = await _repository.GetParentMenusByRoleIdAsync(roleId);

        return menus.Select(x => new SidebarGroupDto
        {
            Id = x.Id,
            Title = x.Title,
            Route = x.Route,
            Icon = x.Icon,
            DisplayOrder = x.DisplayOrder
        }).ToList();
       
    }

    public async Task<List<SidebarMenuDto>> GetMenuForUserAsync(int roleId, int userId)
    {
        var menus = await _repository.GetMenusForUserAsync(roleId, userId);
        var groupIds = (await _repository.GetAllMenusAsync())
            .Where(menu => menu.IsActive && menu.ParentId.HasValue)
            .Select(menu => menu.ParentId!.Value)
            .ToHashSet();
        return menus.Select(menu =>
        {
            var dto = MapMenu(menu);
            dto.IsGroup = groupIds.Contains(menu.Id);
            return dto;
        }).ToList();
    }

    public async Task<List<SidebarMenuDto>> GetAllMenusAsync()
    {
        var menus = await _repository.GetAllMenusAsync();
        var results = new List<SidebarMenuDto>(menus.Count);
        var groupIds = menus.Where(menu => menu.IsActive && menu.ParentId.HasValue)
            .Select(menu => menu.ParentId!.Value)
            .ToHashSet();
        foreach (var menu in menus)
        {
            var dto = MapMenu(menu);
            dto.IsGroup = groupIds.Contains(menu.Id);
            dto.RoleIds = await _repository.GetRoleIdsByMenuIdAsync(menu.Id);
            dto.UserIds = await _repository.GetUserIdsByMenuIdAsync(menu.Id);
            results.Add(dto);
        }
        return results;
    }

    public async Task<List<SidebarMenuDto>> GetChildMenusAsync(
        int roleId,
        int parentId)
    {
        var menus = await _repository.GetChildMenusByRoleIdAsync(
            roleId,
            parentId);

        return menus.Select(MapMenu).ToList();
    }

    public async Task<SidebarMenuDto?> GetByIdAsync(int id)
    {
        var menu = await _repository.GetByIdAsync(id);

        if (menu == null)
            return null;

        var dto = MapMenu(menu);
        dto.RoleIds = await _repository.GetRoleIdsByMenuIdAsync(menu.Id);
        dto.UserIds = await _repository.GetUserIdsByMenuIdAsync(menu.Id);
        return dto;
    }

    public async Task<(bool Success, string Message, int? Id)> CreateAsync(
       CreateSidebarMenuDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return (false, "Title is required.", null);

        if (dto.ParentId.HasValue && string.IsNullOrWhiteSpace(dto.Route))
            return (false, "A page under a group must have an Angular route.", null);

        dto.Title = dto.Title.Trim();
        dto.Route = dto.Route?.Trim() ?? string.Empty;

        if (dto.DisplayOrder < 1)
            return (false, "Display order must be at least 1.", null);
        if (await _repository.DisplayOrderExistsAsync(dto.ParentId, dto.DisplayOrder))
            return (false, "That display order is already used by a sibling item.", null);

        if (!string.IsNullOrWhiteSpace(dto.Route) && await _repository.RouteExistsAsync(dto.Route))
            return (false, "This route already exists.", null);

        if (dto.ParentId.HasValue)
        {
            if (!await _repository.ParentExistsAsync(dto.ParentId.Value))
                return (false, "Selected parent must be an active top-level group with no route.", null);
        }

        dto.RoleIds ??= [];
        dto.UserIds ??= [];
        if (string.IsNullOrWhiteSpace(dto.Route) && (dto.RoleIds.Count > 0 || dto.UserIds.Count > 0))
            return (false, "Sidebar groups inherit visibility from their assigned child pages.", null);
        if (!await _repository.RoleIdsExistAsync(dto.RoleIds))
            return (false, "One or more selected roles are invalid or inactive.", null);
        if (!await _repository.UserIdsExistAsync(dto.UserIds))
            return (false, "One or more selected users are invalid or inactive.", null);

        var menu = new SidebarMenu
        {
            Title = dto.Title,
            Route = dto.Route,
            Icon = dto.Icon,
            ParentId = dto.ParentId,
            DisplayOrder = dto.DisplayOrder,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _userService.UserId
            
        };

        var created = await _repository.CreateAsync(menu);

        await _repository.AssignRolesAsync(
            created.Id,
            dto.RoleIds.Distinct().ToList());
        await _repository.AssignUsersAsync(created.Id, dto.UserIds.Distinct().ToList());

        await AuditPermissionAssignmentsAsync(
            created,
            string.Empty,
            string.Empty,
            false,
            [],
            [],
            dto.RoleIds,
            dto.UserIds);

        return (true, "Sidebar menu created successfully.", created.Id);
    }

    public async Task<(bool Success, string Message)> UpdateAsync(
        int id,
        UpdateSidebarMenuDto dto)
    {
        var menu = await _repository.GetByIdAsync(id);

        if (menu == null)
            return (false, "Sidebar menu not found.");

        var oldTitle = menu.Title;
        var oldRoute = menu.Route;
        var oldIsActive = menu.IsActive;
        var oldRoleIds = await _repository.GetRoleIdsByMenuIdAsync(id);
        var oldUserIds = await _repository.GetUserIdsByMenuIdAsync(id);

        if (string.IsNullOrWhiteSpace(dto.Title))
            return (false, "Title is required.");

        if (dto.ParentId.HasValue && string.IsNullOrWhiteSpace(dto.Route))
            return (false, "A page under a group must have an Angular route.");

        dto.Title = dto.Title.Trim();
        dto.Route = dto.Route?.Trim() ?? string.Empty;

        if (dto.DisplayOrder < 1)
            return (false, "Display order must be at least 1.");
        if (await _repository.DisplayOrderExistsAsync(dto.ParentId, dto.DisplayOrder, id))
            return (false, "That display order is already used by a sibling item.");

        if (!string.IsNullOrWhiteSpace(dto.Route) && await _repository.RouteExistsAsync(dto.Route, id))
            return (false, "This route already exists.");

        if (dto.ParentId == id)
            return (false, "A menu cannot be its own parent.");

        if (dto.ParentId.HasValue)
        {
            if (!await _repository.ParentExistsAsync(dto.ParentId.Value))
                return (false, "Selected parent must be an active top-level group with no route.");
        }

        dto.RoleIds ??= [];
        dto.UserIds ??= [];
        if (string.IsNullOrWhiteSpace(dto.Route) && (dto.RoleIds.Count > 0 || dto.UserIds.Count > 0))
            return (false, "Sidebar groups inherit visibility from their assigned child pages.");
        if (!await _repository.RoleIdsExistAsync(dto.RoleIds))
            return (false, "One or more selected roles are invalid or inactive.");
        if (!await _repository.UserIdsExistAsync(dto.UserIds))
            return (false, "One or more selected users are invalid or inactive.");

        menu.Title = dto.Title;
        menu.Route = dto.Route;
        menu.Icon = dto.Icon;
        menu.ParentId = dto.ParentId;
        menu.DisplayOrder = dto.DisplayOrder;
        menu.IsActive = dto.IsActive;
        menu.UpdatedAt = DateTime.UtcNow;
        menu.UpdatedBy = _userService.UserId;

        await _repository.UpdateAsync(menu);

        await _repository.AssignRolesAsync(
            menu.Id,
            dto.RoleIds.Distinct().ToList());
        await _repository.AssignUsersAsync(menu.Id, dto.UserIds.Distinct().ToList());

        await AuditPermissionAssignmentsAsync(
            menu,
            oldTitle,
            oldRoute,
            oldIsActive,
            oldRoleIds,
            oldUserIds,
            dto.RoleIds,
            dto.UserIds);

        return (true, "Sidebar menu updated successfully.");
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var menu = await _repository.GetByIdAsync(id);

        if (menu == null)
            return (false, "Sidebar menu not found.");

        if (await _repository.HasActiveChildrenAsync(id))
            return (false, "Delete or move the child menus before deleting this parent.");

        var oldRoleIds = await _repository.GetRoleIdsByMenuIdAsync(id);
        var oldUserIds = await _repository.GetUserIdsByMenuIdAsync(id);
        var oldIsActive = menu.IsActive;

        await _repository.SoftDeleteAsync(menu);

        await _repository.RemoveRoleAssignmentsAsync(id);
        await _repository.AssignUsersAsync(id, []);

        await AuditPermissionAssignmentsAsync(
            menu,
            menu.Title,
            menu.Route,
            oldIsActive,
            oldRoleIds,
            oldUserIds,
            [],
            []);

        return (true, "Sidebar menu deleted successfully.");
    }

    private static SidebarMenuDto MapMenu(SidebarMenu menu) => new()
    {
        Id = menu.Id,
        Title = menu.Title,
        Route = menu.Route,
        Icon = menu.Icon,
        ParentId = menu.ParentId,
        DisplayOrder = menu.DisplayOrder,
        IsActive = menu.IsActive,
        IsGroup = menu.Children.Count > 0
    };

    private async Task AuditPermissionAssignmentsAsync(
        SidebarMenu menu,
        string oldTitle,
        string oldRoute,
        bool oldIsActive,
        List<int> oldRoleIds,
        List<int> oldUserIds,
        List<int> newRoleIds,
        List<int> newUserIds)
    {
        var previousRoles = oldRoleIds.Distinct().Order().ToList();
        var previousUsers = oldUserIds.Distinct().Order().ToList();
        var currentRoles = newRoleIds.Distinct().Order().ToList();
        var currentUsers = newUserIds.Distinct().Order().ToList();

        var rolesChanged = !previousRoles.SequenceEqual(currentRoles);
        var usersChanged = !previousUsers.SequenceEqual(currentUsers);
        var routeChanged = !string.Equals(oldRoute, menu.Route, StringComparison.Ordinal);
        var activeChanged = oldIsActive != menu.IsActive;
        if (!rolesChanged && !usersChanged && !routeChanged && !activeChanged)
            return;

        if (previousRoles.Count == 0 && previousUsers.Count == 0
            && currentRoles.Count == 0 && currentUsers.Count == 0)
            return;

        var roleNames = await _repository.GetRoleNamesByIdsAsync(previousRoles.Concat(currentRoles).ToList());
        var userNames = await _repository.GetUserNamesByIdsAsync(previousUsers.Concat(currentUsers).ToList());

        var oldValues = JsonSerializer.Serialize(new
        {
            Permission = new { Title = oldTitle, Route = oldRoute, IsActive = oldIsActive },
            Roles = previousRoles.Select(id => new { Id = id, Name = roleNames.GetValueOrDefault(id, "Unknown role") }),
            Users = previousUsers.Select(id => new { Id = id, Name = userNames.GetValueOrDefault(id, "Unknown user") })
        });

        var newValues = JsonSerializer.Serialize(new
        {
            Permission = new { Title = menu.Title, Route = menu.Route, IsActive = menu.IsActive },
            Roles = currentRoles.Select(id => new { Id = id, Name = roleNames.GetValueOrDefault(id, "Unknown role") }),
            Users = currentUsers.Select(id => new { Id = id, Name = userNames.GetValueOrDefault(id, "Unknown user") })
        });

        var hasGrants = currentRoles.Except(previousRoles).Any()
            || currentUsers.Except(previousUsers).Any()
            || (!oldIsActive && menu.IsActive && currentRoles.Concat(currentUsers).Any());
        var hasRevocations = previousRoles.Except(currentRoles).Any()
            || previousUsers.Except(currentUsers).Any()
            || (oldIsActive && !menu.IsActive && previousRoles.Concat(previousUsers).Any());
        if (routeChanged && !hasGrants && !hasRevocations)
        {
            hasGrants = true;
            hasRevocations = true;
        }
        var action = hasGrants && hasRevocations
            ? "UpdateAccess"
            : hasGrants ? "Grant" : "Revoke";

        await _auditLog.LogAsync(
            _userService.UserId,
            action,
            "SidebarPermission",
            menu.Id.ToString(),
            oldValues,
            newValues);
    }


    //private static void SortMenus(List<SidebarMenuDto> menus)
    //{
    //    menus.Sort((a, b) => a.DisplayOrder.CompareTo(b.DisplayOrder));

    //    foreach (var menu in menus) 
    //    {
    //        SortMenus(menu.Children);        
    //    }

    //}
}
