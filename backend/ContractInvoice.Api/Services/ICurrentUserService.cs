namespace ContractInvoice.Api.Services;

public interface ICurrentUserService
{
    Task<string?> GetPersonalCodeAsync();
}