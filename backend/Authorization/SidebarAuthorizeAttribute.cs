using Microsoft.AspNetCore.Authorization;

namespace backend.Authorization;

public class SidebarAuthorizeAttribute : AuthorizeAttribute
{
    private const string PolicyPrefix = "Sidebar:";

    public SidebarAuthorizeAttribute(string route)
    {
        Policy = $"{PolicyPrefix}{route}";
    }
}
