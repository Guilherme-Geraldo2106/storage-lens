using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class StorageItemFilterTests
{
    private static StorageItem CreateItem(string name, StorageItemType type, long size = 100) =>
        new()
        {
            Path = $@"C:\Test\{name}",
            Name = name,
            ParentPath = @"C:\Test",
            ItemType = type,
            Size = size,
            CreationTime = DateTime.Now,
            LastWriteTime = DateTime.Now,
            LastAccessTime = DateTime.Now
        };

    [Fact]
    public void Apply_FiltersByName()
    {
        var items = new[]
        {
            CreateItem("alpha.txt", StorageItemType.File),
            CreateItem("beta.log", StorageItemType.File)
        };

        var filter = new StorageItemFilter { NameFilter = "alpha" };
        var result = filter.Apply(items).ToList();

        Assert.Single(result);
        Assert.Equal("alpha.txt", result[0].Name);
    }

    [Fact]
    public void Apply_FiltersByExtension()
    {
        var items = new[]
        {
            CreateItem("file.tmp", StorageItemType.File),
            CreateItem("file.log", StorageItemType.File),
            CreateItem("folder", StorageItemType.Folder, 0)
        };

        var filter = new StorageItemFilter { ExtensionFilter = ".tmp" };
        var result = filter.Apply(items).ToList();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, i => i.Name == "file.tmp");
        Assert.Contains(result, i => i.ItemType == StorageItemType.Folder);
    }

    [Fact]
    public void Apply_FiltersByMinimumSize()
    {
        var items = new[]
        {
            CreateItem("small.txt", StorageItemType.File, 50),
            CreateItem("large.txt", StorageItemType.File, 500)
        };

        var filter = new StorageItemFilter { MinimumSizeBytes = 100 };
        var result = filter.Apply(items).ToList();

        Assert.Single(result);
        Assert.Equal("large.txt", result[0].Name);
    }

    [Fact]
    public void Apply_FiltersByType()
    {
        var items = new[]
        {
            CreateItem("file.txt", StorageItemType.File),
            CreateItem("folder", StorageItemType.Folder)
        };

        var filter = new StorageItemFilter { TypeFilter = ItemTypeFilter.FilesOnly };
        var result = filter.Apply(items).ToList();

        Assert.Single(result);
        Assert.Equal(StorageItemType.File, result[0].ItemType);
    }
}
