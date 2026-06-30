using StorageLens.Core.Abstractions;

namespace StorageLens.Core.Tests.Fakes;

public sealed class FakeReparsePointDetector : IReparsePointDetector
{
    private readonly HashSet<string> _reparsePoints;

    public FakeReparsePointDetector(IEnumerable<string>? reparsePoints = null)
    {
        _reparsePoints = reparsePoints?
            .Select(p => Path.GetFullPath(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase)
            ?? [];
    }

    public bool IsReparsePoint(string path)
    {
        var fullPath = Path.GetFullPath(path);
        return _reparsePoints.Contains(fullPath);
    }

    public bool IsReparsePoint(string path, FileAttributes attributes) =>
        IsReparsePoint(path);

    public void AddReparsePoint(string path) =>
        _reparsePoints.Add(Path.GetFullPath(path));
}
