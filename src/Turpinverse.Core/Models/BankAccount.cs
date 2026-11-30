namespace Turpinverse.Core.Models;

public sealed record BankAccount
{
    public required string BankAccountId { get; init; }
    public required string Name { get; init; }
    public required string Currency { get; init; }
}
