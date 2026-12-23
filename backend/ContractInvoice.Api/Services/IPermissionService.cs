namespace ContractInvoice.Api.Services;

public interface IPermissionService
{
    Task<bool> HasCurrentUserPermissionAsync(string moduleName);
}