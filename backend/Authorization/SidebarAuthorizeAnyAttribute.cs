using Microsoft.AspNetCore.Authorization;

namespace backend.Authorization;

public sealed class SidebarAuthorizeAnyAttribute : AuthorizeAttribute
{
    private const string PolicyPrefix = "SidebarAny:";

    public SidebarAuthorizeAnyAttribute(params string[] routes)
    {
        Policy = $"{PolicyPrefix}{string.Join("|", routes)}";
    }
}
