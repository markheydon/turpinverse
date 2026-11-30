namespace Turpinverse.Core.Models;

public sealed record RecurringInvoice
{
    public required string RecurringInvoiceId { get; init; }
    public required string AccountId { get; init; }
    public string? ContactId { get; init; }
    public string? ProjectId { get; init; }
    public required string Frequency { get; init; }
    public required string Status { get; init; }
    public required string NextIssueDate { get; init; }
    public required string Currency { get; init; }
    public required IReadOnlyList<RecurringInvoiceLine> Lines { get; init; }
}
