using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public static class ScanTreeUpdater
{
    public static void ApplyDeletionResults(IList<StorageItem> items, DeletionResult result)
    {
        var successfulPaths = result.ItemResults
            .Where(r => r.Success)
            .Select(r => PathHelper.Normalize(r.Path))
            .ToList();

        RemoveItems(items, successfulPaths);
    }

    public static void RemoveItems(IList<StorageItem> items, IEnumerable<string> deletedPaths)
    {
        var pathsToRemove = BuildRemovalSet(deletedPaths, items);
        if (pathsToRemove.Count == 0)
            return;

        var removedItems = items
            .Where(i => pathsToRemove.Contains(i.Path))
            .ToList();

        var topLevelRemoved = removedItems
            .Where(removed => !removedItems.Any(other =>
                other.Path != removed.Path && IsChildPath(other.Path, removed.Path)))
            .ToList();

        foreach (var removed in topLevelRemoved)
        {
            var sizeDelta = removed.ItemType == StorageItemType.Folder ? removed.Size : removed.Size;
            var fileDelta = removed.ItemType == StorageItemType.Folder ? removed.FileCount : 1;
            UpdateAncestors(items, removed.ParentPath, -sizeDelta, -fileDelta);
        }

        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (pathsToRemove.Contains(items[i].Path))
                items.RemoveAt(i);
        }
    }

    private static HashSet<string> BuildRemovalSet(IEnumerable<string> deletedPaths, IList<StorageItem> items)
    {
        var removalSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var deletedPath in deletedPaths)
        {
            var normalized = PathHelper.Normalize(deletedPath);
            removalSet.Add(normalized);

            foreach (var item in items)
            {
                if (IsChildPath(normalized, item.Path))
                    removalSet.Add(item.Path);
            }
        }

        return removalSet;
    }

    private static void UpdateAncestors(IList<StorageItem> items, string startPath, long sizeDelta, int fileDelta)
    {
        var currentPath = startPath;
        while (!string.IsNullOrEmpty(currentPath))
        {
            var parent = items.FirstOrDefault(i =>
                i.Path.Equals(currentPath, StringComparison.OrdinalIgnoreCase));

            if (parent is not null)
            {
                parent.Size = Math.Max(0, parent.Size + sizeDelta);
                parent.FileCount = Math.Max(0, parent.FileCount + fileDelta);
            }

            var nextParent = PathHelper.GetParentPath(currentPath);
            if (nextParent.Equals(currentPath, StringComparison.OrdinalIgnoreCase))
                break;

            currentPath = nextParent;
        }
    }

    private static bool IsChildPath(string parentPath, string childPath)
    {
        var parent = parentPath.TrimEnd('\\');
        return childPath.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase);
    }
}
