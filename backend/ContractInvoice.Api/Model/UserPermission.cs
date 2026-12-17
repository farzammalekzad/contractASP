using System.ComponentModel.DataAnnotations;

namespace ContractInvoice.Api.Model;

public class UserPermission
{
    public int Id { get; set; }

    [Required]
    [MaxLength(20)]
    public string PersonalCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ModuleName { get; set; } = string.Empty;

    public bool IsAllowed { get; set; }
}