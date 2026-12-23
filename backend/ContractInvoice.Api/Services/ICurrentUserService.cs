namespace ContractInvoice.Api.Services;
using ContractInvoice.Api.Model;

public interface ICurrentUserService
{
    Task<string?> GetPersonalCodeAsync();
    Task<string?> GetCurrentUserFullNameAsync();
    Task<List<PersonalInfo>> GetAllPersonnelAsync();
}