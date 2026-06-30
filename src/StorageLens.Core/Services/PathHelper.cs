namespace StorageLens.Core.Services;

public static class PathHelper
{
    private const int MaxPathLength = 260;

    public static string Normalize(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path.Trim());

        if (fullPath.StartsWith(@"\\?\", StringComparison.Ordinal))
            return fullPath;

        if (fullPath.Length >= MaxPathLength || fullPath.Contains('?'))
            return @"\\?\" + fullPath;

        return fullPath;
    }

    public static string ToDisplayPath(string path) =>
        path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path[4..] : path;

    public static string GetParentPath(string path)
    {
        var displayPath = ToDisplayPath(path);
        var parent = Path.GetDirectoryName(displayPath);
        return parent is null ? displayPath : Normalize(parent);
    }

    public static bool IsDirectChild(string parentPath, string childPath)
    {
        if (string.IsNullOrWhiteSpace(parentPath) || string.IsNullOrWhiteSpace(childPath))
            return false;

        var normalizedParent = Normalize(parentPath);
        var normalizedChild = Normalize(childPath);

        if (string.Equals(normalizedParent, normalizedChild, StringComparison.OrdinalIgnoreCase))
            return false;

        var childParentPath = GetParentPath(normalizedChild);
        if (string.IsNullOrEmpty(childParentPath))
            return false;

        var parentDisplay = ToDisplayPath(normalizedParent).TrimEnd('\\', '/');
        var childParentDisplay = ToDisplayPath(childParentPath).TrimEnd('\\', '/');

        return string.Equals(parentDisplay, childParentDisplay, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsDriveRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var displayPath = ToDisplayPath(Normalize(path)).TrimEnd('\\', '/');
        var root = Path.GetPathRoot(displayPath);
        if (root is null)
            return false;

        var trimmedRoot = root.TrimEnd('\\', '/');
        return string.Equals(displayPath, trimmedRoot, StringComparison.OrdinalIgnoreCase);
    }
}
