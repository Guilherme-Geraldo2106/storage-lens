namespace StorageLens.Core.Models;

public sealed class ScanProgress
{
    public required string CurrentPath { get; init; }
    public int ItemsProcessed { get; init; }
    public int DirectoriesProcessed { get; init; }
    public int SkippedItems { get; init; }
    public int InaccessibleItems { get; init; }
    public int ReparsePointsSkipped { get; init; }
    public int OtherSkippedItems { get; init; }
    public long TotalBytesFound { get; init; }
    public bool IsComplete { get; init; }
    public StorageItem? LatestItem { get; init; }
}
