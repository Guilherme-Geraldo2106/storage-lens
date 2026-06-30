using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public static class SelectedSizeCalculator
{
    public static long Calculate(IEnumerable<StorageItem> selectedItems, IReadOnlyList<StorageItem> allItems)
    {
        var selectedList = selectedItems.ToList();
        if (selectedList.Count == 0)
            return 0;

        long total = 0;

        foreach (var item in selectedList.OrderByDescending(i => i.Path.Length))
        {
            if (IsChildOfAnySelectedFolder(item, selectedList))
                continue;

            total += item.Size;
        }

        return total;
    }

    private static bool IsChildOfAnySelectedFolder(StorageItem item, IReadOnlyList<StorageItem> selectedItems)
    {
        foreach (var candidate in selectedItems)
        {
            if (candidate.Path.Equals(item.Path, StringComparison.OrdinalIgnoreCase))
                continue;

            if (candidate.ItemType == StorageItemType.Folder && IsChildPath(candidate.Path, item.Path))
                return true;
        }

        return false;
    }

    private static bool IsChildPath(string parentPath, string childPath)
    {
        var parent = parentPath.TrimEnd('\\');
        return childPath.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase);
    }
}
