using Microsoft.EntityFrameworkCore;

namespace ContractInvoice.Api.Services;

public class PermissionService : IPermissionService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public PermissionService(
        AppDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<bool> HasCurrentUserPermissionAsync(string moduleName)
    {
        var personalCode = await _currentUserService.GetPersonalCodeAsync();

        if (string.IsNullOrWhiteSpace(personalCode))
            return false;

        return await _context.UserPermissions
            .AnyAsync(p =>
                p.PersonalCode == personalCode &&
                p.ModuleName == moduleName &&
                p.IsAllowed);
    }
}