using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public sealed class StorageItemSorter
{
    public SortField SortField { get; set; } = SortField.Size;
    public bool SortDescending { get; set; } = true;

    public IEnumerable<StorageItem> Apply(IEnumerable<StorageItem> items)
    {
        var ordered = SortField switch
        {
            SortField.Name => SortDescending
                ? items.OrderByDescending(i => i.Name, StringComparer.OrdinalIgnoreCase)
                : items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase),
            SortField.Size => SortDescending
                ? items.OrderByDescending(i => i.Size)
                : items.OrderBy(i => i.Size),
            SortField.LastWriteTime => SortDescending
                ? items.OrderByDescending(i => i.LastWriteTime)
                : items.OrderBy(i => i.LastWriteTime),
            SortField.LastAccessTime => SortDescending
                ? items.OrderByDescending(i => i.LastAccessTime)
                : items.OrderBy(i => i.LastAccessTime),
            _ => items
        };

        return ordered;
    }
}
