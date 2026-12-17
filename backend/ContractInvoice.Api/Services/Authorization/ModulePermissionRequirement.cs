using Microsoft.AspNetCore.Authorization;

namespace ContractInvoice.Api.Services.Authorization;

public class ModulePermissionRequirement(string moduleName)
    : IAuthorizationRequirement
{
    public string ModuleName { get; } = moduleName;
}