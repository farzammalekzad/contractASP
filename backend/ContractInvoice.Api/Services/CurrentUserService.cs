using ContractInvoice.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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
}