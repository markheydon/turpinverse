namespace Turpinverse.Core.Models;

public sealed record BankTransactionExplanation
{
    public required string ExplanationId { get; init; }
    public required string DatedOn { get; init; }
    public required string Description { get; init; }
    public required decimal GrossValue { get; init; }
    public required string Currency { get; init; }
    public string? SpendCategory { get; init; }
    public string? ProjectId { get; init; }
    public string? RebillType { get; init; }
    public decimal? RebillFactor { get; init; }
    public string? InvoiceId { get; init; }
    public string? BillId { get; init; }
    public string? FromBankAccountId { get; init; }
    public string? ToBankAccountId { get; init; }
    public bool? IsCapitalPurchase { get; init; }
    public string? CapitalAssetId { get; init; }
}
