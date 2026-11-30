namespace Turpinverse.Core.Models;

public sealed record CanonNote
{
    public required string NoteId { get; init; }
    public required string Body { get; init; }
    public required string DatedOn { get; init; }
    public string? ContactId { get; init; }
    public string? ProjectId { get; init; }
}
