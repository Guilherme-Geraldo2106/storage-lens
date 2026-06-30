using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public sealed class StorageItemFilter
{
    public string NameFilter { get; set; } = string.Empty;
    public string ExtensionFilter { get; set; } = string.Empty;
    public long? MinimumSizeBytes { get; set; }
    public ItemTypeFilter TypeFilter { get; set; } = ItemTypeFilter.All;

    public IEnumerable<StorageItem> Apply(IEnumerable<StorageItem> items)
    {
        var query = items;

        if (!string.IsNullOrWhiteSpace(NameFilter))
        {
            query = query.Where(i =>
                i.Name.Contains(NameFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(ExtensionFilter))
        {
            var extensions = ExtensionFilter
                .Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(e => e.StartsWith('.') ? e : $".{e}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            query = query.Where(i =>
                i.ItemType == StorageItemType.Folder
                || extensions.Contains(Path.GetExtension(i.Name)));
        }

        if (MinimumSizeBytes.HasValue)
            query = query.Where(i => i.Size >= MinimumSizeBytes.Value);

        query = TypeFilter switch
        {
            ItemTypeFilter.FilesOnly => query.Where(i => i.ItemType == StorageItemType.File),
            ItemTypeFilter.FoldersOnly => query.Where(i => i.ItemType == StorageItemType.Folder),
            _ => query
        };

        return query;
    }
}
