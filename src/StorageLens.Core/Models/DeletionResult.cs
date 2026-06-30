namespace StorageLens.Core.Models;

public sealed class DeletionResult
{
    public required IReadOnlyList<DeletionItemResult> ItemResults { get; init; }
    public int SuccessCount => ItemResults.Count(r => r.Success);
    public int FailureCount => ItemResults.Count(r => !r.Success && !r.Ignored);
    public int IgnoredCount => ItemResults.Count(r => r.Ignored);
    public long RecoveredBytes { get; init; }
}
