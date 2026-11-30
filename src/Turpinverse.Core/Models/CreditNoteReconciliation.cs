namespace Turpinverse.Core.Models;

public sealed record CreditNoteReconciliation
{
    public required string ReconciliationId { get; init; }
    public required string CreditNoteId { get; init; }
    public required string InvoiceId { get; init; }
    public required decimal GrossValue { get; init; }
    public required string DatedOn { get; init; }
}
