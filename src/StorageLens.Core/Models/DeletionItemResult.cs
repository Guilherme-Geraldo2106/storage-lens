namespace StorageLens.Core.Models;

public sealed class DeletionItemResult
{
    public required string Path { get; init; }
    public bool Success { get; init; }
    public bool Ignored { get; init; }
    public string? ErrorMessage { get; init; }
}
