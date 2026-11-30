namespace Turpinverse.Core.Models;

public sealed record PriceListItem
{
    public required string PriceListItemId { get; init; }
    public required string Code { get; init; }
    public required string Description { get; init; }
    public required decimal Price { get; init; }
    public required string ItemType { get; init; }
    public required decimal Quantity { get; init; }
    public required string VatStatus { get; init; }
    public string? ProductId { get; init; }
    public string? StockItemId { get; init; }
}
