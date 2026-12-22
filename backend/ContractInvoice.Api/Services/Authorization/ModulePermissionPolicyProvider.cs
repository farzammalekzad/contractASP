using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace ContractInvoice.Api.Services.Authorization;

public class ModulePermissionPolicyProvider
    : DefaultAuthorizationPolicyProvider
{
    public ModulePermissionPolicyProvider(
        IOptions<AuthorizationOptions> options)
        : base(options)
    {
    }

    public override Task<AuthorizationPolicy?> GetPolicyAsync(
        string policyName)
    {
        const string prefix = "Module:";

        if (policyName.StartsWith(
            prefix,
            StringComparison.OrdinalIgnoreCase))
        {
            var moduleName = policyName[prefix.Length..];

            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(
                    new ModulePermissionRequirement(moduleName))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return base.GetPolicyAsync(policyName);
    }
}
