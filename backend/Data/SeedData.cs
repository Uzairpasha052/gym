using backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public static class SeedData
{
    private const string AdminRoleName = "Admin";
    private const string AdminEmail = "admin@gmail.com";
    private const string InitialAdminPassword = "Admin@123";

    private sealed record SidebarMenuSeed(
        int Id,
        string Title,
        string Route,
        string Icon,
        int DisplayOrder,
        int? ParentId = null
    );

    private static readonly SidebarMenuSeed[] InitialSidebarMenus =
    [
        new(2, "Users", "/users", "fa-regular fa-users", 1, 15),
        new(3, "Attendance Record", "/attendance", "fa-solid fa-clipboard-check", 2, 14),
        new(4, "Member", "/players", "fa-solid fa-users", 2, 15),
        new(5, "General Reports", "/reports", "fa-solid fa-file-invoice", 2, 17),
        new(6, "Audit Logs", "/audit-logs", "fa-solid fa-clipboard-list", 1, 17),
        new(7, "Configuration", "/configuration", "fa-solid fa-gears", 1, 12),
        new(8, "Memberships", "/membership", "fa-solid fa-id-card", 3, 15),
        new(9, "Expiring Fees", "/expiring-members", "fa-regular fa-bell", 3, 16),
        new(10, "Cash In", "/cash/in", "fa-solid fa-money-bill-transfer", 1, 16),
        new(11, "Cash Out", "/cash/out", "fa-solid fa-arrow-up-from-bracket", 2, 16),
        new(12, "Setting", "", "fa-solid fa-sliders", 5),
        new(13, "Take Attendance", "/take-attendance", "material-symbols:fact-check-outline", 1, 14),
        new(14, "Attendance", "", "fa-solid fa-calendar-check", 2),
        new(15, "Participants", "", "fa-solid fa-users", 1),
        new(16, "Finance", "", "fa-solid fa-wallet", 3),
        new(17, "Reports", "", "fa-solid fa-chart-pie", 4),
        new(18, "Dashboard", "/dashboard", "fa-solid fa-house", 0),
        new(19, "Documents", "/documents", "fa-solid fa-file-lines", 2, 12)
    ];

    public static async Task Initialize(AppDbContext context)
    {
        var adminRole = await context.Roles
            .FirstOrDefaultAsync(role => role.Name == AdminRoleName);

        if (adminRole is null)
        {
            adminRole = new Role
            {
                Name = AdminRoleName,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            context.Roles.Add(adminRole);
            await context.SaveChangesAsync();
        }
        else if (!adminRole.IsActive || adminRole.IsDeleted)
        {
            adminRole.IsActive = true;
            adminRole.IsDeleted = false;
            adminRole.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }

        var adminExists = await context.Users
            .AnyAsync(user => user.Email == AdminEmail);

        if (!adminExists)
        {
            var admin = new User
            {
                FullName = "System Admin",
                Email = AdminEmail,
                RoleId = adminRole.Id,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };

            admin.Password = new PasswordHasher<User>()
                .HashPassword(admin, InitialAdminPassword);

            context.Users.Add(admin);
            await context.SaveChangesAsync();
        }

        await SeedSidebarMenusAsync(context);

        // Preserve existing grants for other roles and users. Ensure Admin has
        // direct access to every active page, including pages added later.
        var pageIds = await context.SidebarMenus
            .Where(menu => menu.IsActive && !menu.IsDeleted && menu.Route != "")
            .Select(menu => menu.Id)
            .ToListAsync();

        var existingAdminPageIds = await context.RoleSidebarMenus
            .Where(assignment => assignment.RoleId == adminRole.Id)
            .Select(assignment => assignment.SidebarMenuId)
            .ToListAsync();

        var grantsToAdd = pageIds
            .Except(existingAdminPageIds)
            .Select(menuId => new RoleSidebarMenu
            {
                RoleId = adminRole.Id,
                SidebarMenuId = menuId,
                CreatedAt = DateTime.UtcNow
            });

        context.RoleSidebarMenus.AddRange(grantsToAdd);
        await context.SaveChangesAsync();
    }

    private static async Task SeedSidebarMenusAsync(AppDbContext context)
    {
        if (await context.SidebarMenus.AnyAsync())
        {
            await SynchronizeSeededRoutesAsync(context);
            return;
        }

        if (!context.Database.IsSqlServer())
        {
            context.SidebarMenus.AddRange(InitialSidebarMenus.Select(CreateSidebarMenu));
            await context.SaveChangesAsync();
            return;
        }

        // Keep the IDs and ParentIds from the supplied table. ID 1 is intentionally
        // absent from that table, so the first seeded record is ID 2.
        await context.Database.OpenConnectionAsync();
        try
        {
            await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[SidebarMenus] ON");
            context.SidebarMenus.AddRange(InitialSidebarMenus.Select(CreateSidebarMenu));
            await context.SaveChangesAsync();
            await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[SidebarMenus] OFF");
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static async Task SynchronizeSeededRoutesAsync(AppDbContext context)
    {
        var existingMenus = await context.SidebarMenus
            .Where(menu => !menu.IsDeleted)
            .ToListAsync();

        foreach (var seed in InitialSidebarMenus.Where(menu => !string.IsNullOrWhiteSpace(menu.Route)))
        {
            var menu = existingMenus.FirstOrDefault(item =>
                string.Equals(item.Route, seed.Route, StringComparison.OrdinalIgnoreCase));

            // Keep the established IDs for the original seed rows. In particular,
            // this updates the old /cashin and /cashout paths in existing databases.
            if (menu is null && seed.Id <= 17)
                menu = existingMenus.FirstOrDefault(item => item.Id == seed.Id);

            if (menu is not null)
            {
                menu.Route = seed.Route;
                continue;
            }

            // For added pages, let the database assign an ID so existing custom
            // menus cannot be overwritten by a newly allocated seed ID.
            var addedMenu = CreateSidebarMenu(seed);
            addedMenu.Id = 0;
            context.SidebarMenus.Add(addedMenu);
            existingMenus.Add(addedMenu);
        }

        await context.SaveChangesAsync();
    }

    private static SidebarMenu CreateSidebarMenu(SidebarMenuSeed seed) => new()
    {
        Id = seed.Id,
        Title = seed.Title,
        Route = seed.Route,
        Icon = seed.Icon,
        DisplayOrder = seed.DisplayOrder,
        ParentId = seed.ParentId,
        IsActive = true,
        IsDeleted = false,
        CreatedAt = DateTime.UtcNow
    };

}
