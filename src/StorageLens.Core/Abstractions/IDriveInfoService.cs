using StorageLens.Core.Models;

namespace StorageLens.Core.Abstractions;

public interface IDriveInfoService
{
    DriveSpaceInfo? GetDriveInfo(string path);
    string? GetDriveRoot(string path);
}
