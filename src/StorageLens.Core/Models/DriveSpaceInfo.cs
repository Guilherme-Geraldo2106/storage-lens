namespace StorageLens.Core.Models;

public sealed class DriveSpaceInfo
{
    public required string DriveName { get; init; }
    public required string VolumeLabel { get; init; }
    public long TotalBytes { get; init; }
    public long UsedBytes { get; init; }
    public long FreeBytes { get; init; }
    public double UsedPercentage => TotalBytes > 0 ? (double)UsedBytes / TotalBytes * 100.0 : 0.0;
}
