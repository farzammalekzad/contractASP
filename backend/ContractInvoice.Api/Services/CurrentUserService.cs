using ContractInvoice.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ContractInvoice.Api.Model;

public class CurrentUserService : ICurrentUserService
{
    private readonly AppDbContext _dbContext;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(
        AppDbContext dbContext,
        IHttpContextAccessor httpContextAccessor)
    {
        _dbContext = dbContext;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<string?> GetPersonalCodeAsync()
    {
        var windowsUsername = _httpContextAccessor
            .HttpContext?
            .User?
            .Identity?
            .Name;

        if (string.IsNullOrWhiteSpace(windowsUsername))
            return null;

        var username = windowsUsername
            .Split('\\')
            .Last();

        var person = await _dbContext.PersonalInfos
            .FirstOrDefaultAsync(p => p.NetworkUserName == username);

        return person?.HrmPersonelCode;
    }

    public async Task<string?> GetCurrentUserFullNameAsync()
    {
        var windowsUsername = _httpContextAccessor
            .HttpContext?
            .User?
            .Identity?
            .Name;

        if (string.IsNullOrWhiteSpace(windowsUsername))
            return null;

        var username = windowsUsername
            .Split('\\')
            .Last();

        var person = await _dbContext.PersonalInfos
            .FirstOrDefaultAsync(p => p.NetworkUserName == username);

        return person?.FullName;
    }

    public async Task<List<PersonalInfo>> GetAllPersonnelAsync()
    {
        return await _dbContext.PersonalInfos
            .Where(p => p.HrmPersonelCode != null &&
                        p.FullName != null)
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }
}