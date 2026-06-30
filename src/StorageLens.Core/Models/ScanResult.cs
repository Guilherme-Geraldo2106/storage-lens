namespace StorageLens.Core.Models;

public sealed class ScanResult
{
    public required string RootPath { get; init; }
    public required IReadOnlyList<StorageItem> Items { get; init; }
    public long TotalSize { get; init; }
    public int TotalItems { get; init; }
    public int SkippedItems { get; init; }
    public int InaccessibleItems { get; init; }
    public int ReparsePointsSkipped { get; init; }
    public int OtherSkippedItems { get; init; }
    public bool WasCancelled { get; init; }
}
