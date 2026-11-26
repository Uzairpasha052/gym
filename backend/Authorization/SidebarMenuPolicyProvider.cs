using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace backend.Authorization;

public class SidebarMenuPolicyProvider : IAuthorizationPolicyProvider
{

    private const string PolicyPrefix = "Sidebar:";
    private const string AnyPolicyPrefix = "SidebarAny:";

    private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

    public SidebarMenuPolicyProvider(
        IOptions<AuthorizationOptions> options)
    {
        _fallbackPolicyProvider =
            new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(AnyPolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var routes = policyName[AnyPolicyPrefix.Length..]
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (routes.Length == 0)
                return Task.FromResult<AuthorizationPolicy?>(null);

            var anyPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new SidebarMenuRequirement(routes))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(anyPolicy);
        }

        if (policyName.StartsWith(
            PolicyPrefix,
            StringComparison.OrdinalIgnoreCase))
        {
            var route = policyName.Substring(PolicyPrefix.Length);

            if (string.IsNullOrWhiteSpace(route))
                return Task.FromResult<AuthorizationPolicy?>(null);

            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new SidebarMenuRequirement(route))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return _fallbackPolicyProvider.GetPolicyAsync(policyName);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync()
    {
        return _fallbackPolicyProvider.GetDefaultPolicyAsync();
    }

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync()
    {
        return _fallbackPolicyProvider.GetFallbackPolicyAsync();
    }

}
