using CommunityToolkit.Mvvm.ComponentModel;
using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.App.ViewModels;

public sealed partial class StorageItemViewModel : ObservableObject
{
    public StorageItemViewModel(StorageItem item, long totalAnalyzedSize)
    {
        Item = item;
        TotalAnalyzedSize = totalAnalyzedSize;
    }

    public StorageItem Item { get; }

    public long TotalAnalyzedSize { get; private set; }

    [ObservableProperty]
    private bool _isSelected;

    public string Name => Item.Name;
    public string Path => PathHelper.ToDisplayPath(Item.Path);
    public string ItemTypeDisplay => Item.ItemType == StorageItemType.Folder ? "Pasta" : "Arquivo";
    public string FormattedSize => ByteFormatter.Format(Item.Size);
    public int FileCount => Item.FileCount;
    public DateTime CreationTime => Item.CreationTime;
    public DateTime LastWriteTime => Item.LastWriteTime;
    public DateTime LastAccessTime => Item.LastAccessTime;
    public string SizePercentage => ByteFormatter.FormatPercentage(Item.GetSizePercentage(TotalAnalyzedSize));
    public bool IsFolder => Item.ItemType == StorageItemType.Folder;

    public void UpdateTotalSize(long totalAnalyzedSize)
    {
        TotalAnalyzedSize = totalAnalyzedSize;
        OnPropertyChanged(nameof(SizePercentage));
    }
}
