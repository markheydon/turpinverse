namespace Turpinverse.Core.Models;

public sealed record BillLine
{
    public required string Description { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }
    public required string TaxRateId { get; init; }
    public required decimal LineTotal { get; init; }
    public string? ProductId { get; init; }
    public string? ProjectId { get; init; }
    public string? RebillType { get; init; }
    public decimal? RebillFactor { get; init; }
    public string? RebillToProjectId { get; init; }
}
