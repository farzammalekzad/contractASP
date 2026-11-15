
namespace ContractInvoice.Api.Model;

public class PaymentContractAllocation
{
    public int Id { get; set; }

    public int PaymentDocumentId { get; set; }

    public int ContractId { get; set; }

    public decimal GoodPerformance { get; set; } = 0m;

    public decimal InsuranceDeposit { get; set; } = 0m;

    public decimal ObligationsDeposit { get; set; } = 0m;

    public PaymentDocument PaymentDocument { get; set; } = null!;

    public Contract Contract { get; set; } = null!;
}
