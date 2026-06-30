namespace StorageLens.Core.Models;

public sealed class StorageItem
{
    public required string Path { get; init; }
    public required string Name { get; init; }
    public required string ParentPath { get; init; }
    public required StorageItemType ItemType { get; init; }
    public long Size { get; set; }
    public int FileCount { get; set; }
    public DateTime CreationTime { get; init; }
    public DateTime LastWriteTime { get; init; }
    public DateTime LastAccessTime { get; init; }
    public bool IsAccessible { get; set; } = true;
    public string? AccessError { get; set; }

    public double GetSizePercentage(long totalSize) =>
        totalSize > 0 ? (double)Size / totalSize * 100.0 : 0.0;
}
