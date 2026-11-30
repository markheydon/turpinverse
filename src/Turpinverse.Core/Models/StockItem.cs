namespace Turpinverse.Core.Models;

public sealed record StockItem
{
    public required string StockItemId { get; init; }
    public required string Description { get; init; }
    public required decimal OpeningQuantity { get; init; }
    public required decimal OpeningBalance { get; init; }
    public required string Currency { get; init; }
}
