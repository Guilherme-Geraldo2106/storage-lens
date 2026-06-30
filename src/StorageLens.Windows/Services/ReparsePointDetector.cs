using StorageLens.Core.Abstractions;

namespace StorageLens.Windows.Services;

public sealed class ReparsePointDetector : IReparsePointDetector
{
    public bool IsReparsePoint(string path)
    {
        try
        {
            return IsReparsePoint(path, File.GetAttributes(path));
        }
        catch
        {
            return false;
        }
    }

    public bool IsReparsePoint(string path, FileAttributes attributes) =>
        (attributes & FileAttributes.ReparsePoint) != 0;
}
