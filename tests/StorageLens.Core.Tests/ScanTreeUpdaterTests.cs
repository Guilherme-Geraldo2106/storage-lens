using Microsoft.Extensions.Logging.Abstractions;
using StorageLens.Core.Models;
using StorageLens.Core.Services;
using StorageLens.Core.Tests.Fakes;

namespace StorageLens.Core.Tests;

public class ScanTreeUpdaterTests
{
    [Fact]
    public void ApplyDeletionResults_RemovesItemsAndUpdatesParentSizes()
    {
        var items = new List<StorageItem>
        {
            new() { Path = @"C:\Root", Name = "Root", ParentPath = @"C:\", ItemType = StorageItemType.Folder, Size = 300, FileCount = 2 },
            new() { Path = @"C:\Root\a.txt", Name = "a.txt", ParentPath = @"C:\Root", ItemType = StorageItemType.File, Size = 100 },
            new() { Path = @"C:\Root\b.txt", Name = "b.txt", ParentPath = @"C:\Root", ItemType = StorageItemType.File, Size = 200 }
        };

        var result = new DeletionResult
        {
            ItemResults =
            [
                new DeletionItemResult { Path = @"C:\Root\a.txt", Success = true }
            ]
        };

        ScanTreeUpdater.ApplyDeletionResults(items, result);

        Assert.Equal(2, items.Count);
        Assert.DoesNotContain(items, i => i.Name == "a.txt");
        Assert.Equal(200, items.First(i => i.Name == "Root").Size);
        Assert.Equal(1, items.First(i => i.Name == "Root").FileCount);
    }

    [Fact]
    public void RemoveItems_RemovesFolderAndDescendants()
    {
        var items = new List<StorageItem>
        {
            new() { Path = @"C:\Root", Name = "Root", ParentPath = @"C:\", ItemType = StorageItemType.Folder, Size = 300, FileCount = 2 },
            new() { Path = @"C:\Root\sub", Name = "sub", ParentPath = @"C:\Root", ItemType = StorageItemType.Folder, Size = 300, FileCount = 2 },
            new() { Path = @"C:\Root\sub\a.txt", Name = "a.txt", ParentPath = @"C:\Root\sub", ItemType = StorageItemType.File, Size = 100 },
            new() { Path = @"C:\Root\sub\b.txt", Name = "b.txt", ParentPath = @"C:\Root\sub", ItemType = StorageItemType.File, Size = 200 }
        };

        ScanTreeUpdater.RemoveItems(items, [@"C:\Root\sub"]);

        Assert.Single(items);
        Assert.Equal("Root", items[0].Name);
        Assert.Equal(0, items[0].Size);
    }
}
