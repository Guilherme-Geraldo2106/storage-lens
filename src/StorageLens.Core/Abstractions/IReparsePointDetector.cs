namespace StorageLens.Core.Abstractions;

public interface IReparsePointDetector
{
    bool IsReparsePoint(string path);

    bool IsReparsePoint(string path, FileAttributes attributes);
}
