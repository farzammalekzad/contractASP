using ContractInvoice.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace ContractInvoice.Api.Services.Authorization;

public class ModulePermissionHandler
    : AuthorizationHandler<ModulePermissionRequirement>
{
    private readonly IPermissionService _permissionService;

    public ModulePermissionHandler(
        IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ModulePermissionRequirement requirement)
    {
        var hasPermission = await _permissionService
            .HasCurrentUserPermissionAsync(requirement.ModuleName);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}