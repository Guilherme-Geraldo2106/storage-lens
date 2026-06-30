using StorageLens.Core.Abstractions;
using StorageLens.Core.Models;

namespace StorageLens.Windows.Services;

public sealed class DriveInfoService : IDriveInfoService
{
    public DriveSpaceInfo? GetDriveInfo(string path)
    {
        try
        {
            var root = GetDriveRoot(path);
            if (root is null)
                return null;

            var drive = new DriveInfo(root);
            if (!drive.IsReady)
                return null;

            return new DriveSpaceInfo
            {
                DriveName = drive.Name,
                VolumeLabel = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? drive.Name : drive.VolumeLabel,
                TotalBytes = drive.TotalSize,
                FreeBytes = drive.AvailableFreeSpace,
                UsedBytes = drive.TotalSize - drive.AvailableFreeSpace
            };
        }
        catch
        {
            return null;
        }
    }

    public string? GetDriveRoot(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            var root = Path.GetPathRoot(path);
            return string.IsNullOrWhiteSpace(root) ? null : root;
        }
        catch
        {
            return null;
        }
    }
}
