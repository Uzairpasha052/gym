using Microsoft.AspNetCore.Authorization;

namespace backend.Authorization;

public class SidebarMenuRequirement : IAuthorizationRequirement
{
    public IReadOnlyList<string> Routes { get; }

    public SidebarMenuRequirement(params string[] routes)
    {
        Routes = routes;
    }
}
