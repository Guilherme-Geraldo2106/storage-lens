using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class StorageItemSorterTests
{
    private static StorageItem CreateItem(string name, long size, DateTime modified, DateTime accessed) =>
        new()
        {
            Path = $@"C:\Test\{name}",
            Name = name,
            ParentPath = @"C:\Test",
            ItemType = StorageItemType.File,
            Size = size,
            CreationTime = modified,
            LastWriteTime = modified,
            LastAccessTime = accessed
        };

    [Fact]
    public void Apply_SortsBySizeDescending()
    {
        var items = new[]
        {
            CreateItem("a", 100, DateTime.Now, DateTime.Now),
            CreateItem("b", 500, DateTime.Now, DateTime.Now),
            CreateItem("c", 200, DateTime.Now, DateTime.Now)
        };

        var sorter = new StorageItemSorter { SortField = SortField.Size, SortDescending = true };
        var result = sorter.Apply(items).Select(i => i.Name).ToList();

        Assert.Equal(["b", "c", "a"], result);
    }

    [Fact]
    public void Apply_SortsByNameAscending()
    {
        var items = new[]
        {
            CreateItem("charlie", 1, DateTime.Now, DateTime.Now),
            CreateItem("alpha", 1, DateTime.Now, DateTime.Now),
            CreateItem("bravo", 1, DateTime.Now, DateTime.Now)
        };

        var sorter = new StorageItemSorter { SortField = SortField.Name, SortDescending = false };
        var result = sorter.Apply(items).Select(i => i.Name).ToList();

        Assert.Equal(["alpha", "bravo", "charlie"], result);
    }

    [Fact]
    public void Apply_SortsByLastAccessTime()
    {
        var now = DateTime.Now;
        var items = new[]
        {
            CreateItem("old", 1, now, now.AddDays(-3)),
            CreateItem("new", 1, now, now.AddDays(-1))
        };

        var sorter = new StorageItemSorter { SortField = SortField.LastAccessTime, SortDescending = true };
        var result = sorter.Apply(items).Select(i => i.Name).ToList();

        Assert.Equal(["new", "old"], result);
    }
}
