
namespace ContractInvoice.Api.Services;

public static class ContractTypeMapper
{
    public static string ToDatabase(string? type)
    {
        return type switch
        {
            "درآمدی" => "INCOME",
            "هزینه‌ای" => "COST",
            "داخلی" => "INTERNAL",
            _ => throw new ArgumentException("نوع قرارداد نامعتبر است.")
        };
    }

    public static string ToDisplay(string? type)
    {
        return type switch
        {
            "INCOME" => "درآمدی",
            "COST" => "هزینه‌ای",
            "INTERNAL" => "داخلی",
            _ => type ?? string.Empty
        };
    }
}
