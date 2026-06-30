using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class SelectedSizeCalculatorTests
{
    [Fact]
    public void Calculate_SumsSelectedFiles()
    {
        var items = new List<StorageItem>
        {
            new() { Path = @"C:\Root", Name = "Root", ParentPath = @"C:\", ItemType = StorageItemType.Folder, Size = 300 },
            new() { Path = @"C:\Root\a.txt", Name = "a.txt", ParentPath = @"C:\Root", ItemType = StorageItemType.File, Size = 100 },
            new() { Path = @"C:\Root\b.txt", Name = "b.txt", ParentPath = @"C:\Root", ItemType = StorageItemType.File, Size = 200 }
        };

        var selected = new[] { items[1], items[2] };
        var total = SelectedSizeCalculator.Calculate(selected, items);

        Assert.Equal(300, total);
    }

    [Fact]
    public void Calculate_UsesFolderSizeWithoutDoubleCountingChildren()
    {
        var items = new List<StorageItem>
        {
            new() { Path = @"C:\Root", Name = "Root", ParentPath = @"C:\", ItemType = StorageItemType.Folder, Size = 300 },
            new() { Path = @"C:\Root\sub", Name = "sub", ParentPath = @"C:\Root", ItemType = StorageItemType.Folder, Size = 300, FileCount = 2 },
            new() { Path = @"C:\Root\sub\a.txt", Name = "a.txt", ParentPath = @"C:\Root\sub", ItemType = StorageItemType.File, Size = 100 },
            new() { Path = @"C:\Root\sub\b.txt", Name = "b.txt", ParentPath = @"C:\Root\sub", ItemType = StorageItemType.File, Size = 200 }
        };

        var selected = new[] { items[1], items[2] };
        var total = SelectedSizeCalculator.Calculate(selected, items);

        Assert.Equal(300, total);
    }
}
