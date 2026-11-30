namespace Turpinverse.Core.Models;

public sealed record CapitalAsset
{
    public required string CapitalAssetId { get; init; }
    public required string Description { get; init; }
    public required string PurchasedOn { get; init; }
    public string? DisposedOn { get; init; }
}
