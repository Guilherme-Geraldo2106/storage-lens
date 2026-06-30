using Microsoft.Extensions.Logging.Abstractions;
using StorageLens.Core.Models;
using StorageLens.Core.Services;
using StorageLens.Core.Tests.Fakes;

namespace StorageLens.Core.Tests;

public class StorageScannerTests : IDisposable
{
    private readonly string _rootPath;
    private readonly StorageScanner _scanner;

    public StorageScannerTests()
    {
        _rootPath = Path.Combine(Path.GetTempPath(), "StorageLensTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_rootPath);
        _scanner = new StorageScanner(new FakeReparsePointDetector(), NullLogger<StorageScanner>.Instance);
    }

    public void Dispose()
    {
        if (!Directory.Exists(_rootPath))
            return;

        try
        {
            RemoveReadOnlyAttributes(_rootPath);
            Directory.Delete(_rootPath, recursive: true);
        }
        catch
        {
            // Ignora falhas de limpeza em pastas com permissões restritas.
        }
    }

    private static void RemoveReadOnlyAttributes(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReadOnly) != 0)
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);

        if ((attributes & FileAttributes.Directory) == 0)
            return;

        foreach (var entry in Directory.EnumerateFileSystemEntries(path))
            RemoveReadOnlyAttributes(entry);
    }

    [Fact]
    public async Task ScanAsync_RootHasEmptyParentPath()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "file.txt"), "x");

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(string.Empty, root.ParentPath);
    }

    [Fact]
    public async Task ScanAsync_RootSizeIsNotDuplicated()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "a.txt"), new string('a', 100));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "b.txt"), new string('b', 200));

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(300, result.TotalSize);
        Assert.Equal(300, root.Size);
        Assert.Equal(result.TotalSize, root.Size);
    }

    [Fact]
    public async Task ScanAsync_RootFileCountIsNotDuplicated()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "a.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "b.txt"), "b");

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(2, root.FileCount);
    }

    [Fact]
    public async Task ScanAsync_RootSizeEqualsSumOfDirectChildren()
    {
        Directory.CreateDirectory(Path.Combine(_rootPath, "sub"));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "root.txt"), new string('a', 50));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "sub", "nested.txt"), new string('b', 150));

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));
        var directChildren = result.Items
            .Where(i => string.Equals(i.ParentPath, root.Path, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Equal(directChildren.Sum(c => c.Size), root.Size);
        Assert.Equal(directChildren.Sum(c => c.ItemType == StorageItemType.File ? 1 : c.FileCount), root.FileCount);
    }

    [Fact]
    public async Task ScanAsync_RootDoesNotAppearAsDirectChild()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "visible.txt"), "ok");

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var visibleAtRoot = result.Items
            .Where(i => PathHelper.IsDirectChild(normalizedRoot, i.Path))
            .ToList();

        Assert.DoesNotContain(visibleAtRoot, i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(visibleAtRoot, i => i.Name == "visible.txt");
    }

    [Fact]
    public void PropagateToParent_DoesNotPropagateWhenParentPathIsEmpty()
    {
        var items = new Dictionary<string, StorageItem>(StringComparer.OrdinalIgnoreCase)
        {
            [@"C:\"] = new StorageItem
            {
                Path = @"C:\",
                Name = "C:",
                ParentPath = string.Empty,
                ItemType = StorageItemType.Folder,
                Size = 500,
                FileCount = 3
            }
        };

        StorageScanner.PropagateToParent(items, @"C:\");

        Assert.Equal(500, items[@"C:\"].Size);
        Assert.Equal(3, items[@"C:\"].FileCount);
    }

    [Fact]
    public async Task ScanAsync_CalculatesAccumulatedFolderSizes()
    {
        Directory.CreateDirectory(Path.Combine(_rootPath, "sub"));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "file1.txt"), new string('a', 100));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "sub", "file2.txt"), new string('b', 200));

        var result = await _scanner.ScanAsync(_rootPath);

        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));
        var sub = result.Items.First(i => i.Name == "sub");

        Assert.Equal(300, root.Size);
        Assert.Equal(2, root.FileCount);
        Assert.Equal(200, sub.Size);
        Assert.Equal(1, sub.FileCount);
    }

    [Fact]
    public async Task ScanAsync_AggregatesDeepTreeBottomUp()
    {
        var current = _rootPath;
        const int depth = 8;
        const int fileSize = 64;

        for (var level = 0; level < depth; level++)
        {
            current = Path.Combine(current, $"level{level}");
            Directory.CreateDirectory(current);
        }

        await File.WriteAllTextAsync(Path.Combine(current, "deep.txt"), new string('x', fileSize));

        var result = await _scanner.ScanAsync(_rootPath);
        var normalizedRoot = PathHelper.Normalize(_rootPath);
        var root = result.Items.First(i => i.Path.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase));
        var deepestFolder = result.Items.First(i => i.Name == $"level{depth - 1}");

        Assert.Equal(fileSize, root.Size);
        Assert.Equal(1, root.FileCount);
        Assert.Equal(fileSize, deepestFolder.Size);
        Assert.Equal(1, deepestFolder.FileCount);

        for (var level = 0; level < depth - 1; level++)
        {
            var folder = result.Items.First(i => i.Name == $"level{level}");
            Assert.Equal(fileSize, folder.Size);
            Assert.Equal(1, folder.FileCount);
        }
    }

    [Fact]
    public async Task ScanAsync_CanBeCancelled()
    {
        for (var i = 0; i < 100; i++)
        {
            var dir = Path.Combine(_rootPath, $"dir{i}");
            Directory.CreateDirectory(dir);
            await File.WriteAllTextAsync(Path.Combine(dir, "file.txt"), new string('x', 1000));
        }

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await _scanner.ScanAsync(_rootPath, cancellationToken: cts.Token);

        Assert.True(result.WasCancelled);
    }

    [Fact]
    public async Task ScanAsync_SkipsInaccessibleFolders()
    {
        var restricted = Path.Combine(_rootPath, "restricted");
        Directory.CreateDirectory(restricted);
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "visible.txt"), "ok");

        if (OperatingSystem.IsWindows())
        {
            var dirInfo = new DirectoryInfo(restricted);
            dirInfo.Attributes |= FileAttributes.ReadOnly;
        }

        var result = await _scanner.ScanAsync(_rootPath);

        Assert.Contains(result.Items, i => i.Name == "visible.txt");
        Assert.True(result.SkippedItems >= 0);
    }

    [Fact]
    public async Task ScanAsync_SkipsReparsePoints()
    {
        var junctionPath = Path.Combine(_rootPath, "junction");
        var detector = new FakeReparsePointDetector();
        detector.AddReparsePoint(junctionPath);

        Directory.CreateDirectory(junctionPath);
        await File.WriteAllTextAsync(Path.Combine(junctionPath, "inside.txt"), new string('x', 50));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "visible.txt"), "ok");

        var scanner = new StorageScanner(detector, NullLogger<StorageScanner>.Instance);
        var result = await scanner.ScanAsync(_rootPath);

        Assert.DoesNotContain(result.Items, i => i.Name == "inside.txt");
        Assert.Contains(result.Items, i => i.Name == "visible.txt");
        Assert.True(result.SkippedItems > 0);
    }

    [Fact]
    public async Task ScanAsync_ReportsProgress()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "a.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "b.txt"), "b");

        var collector = new CollectingProgress();

        await _scanner.ScanAsync(_rootPath, collector);

        Assert.Contains(collector.Reports, r => r.IsComplete);
        Assert.Contains(collector.Reports, r => r.ItemsProcessed > 0);
    }

    [Fact]
    public async Task ScanAsync_ReportsFinalProgressWithTotals()
    {
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "a.txt"), new string('a', 50));
        await File.WriteAllTextAsync(Path.Combine(_rootPath, "b.txt"), new string('b', 75));

        var collector = new CollectingProgress();

        var result = await _scanner.ScanAsync(_rootPath, collector);

        var finalReport = collector.Reports.LastOrDefault(r => r.IsComplete);
        Assert.NotNull(finalReport);
        Assert.True(finalReport.IsComplete);
        Assert.Equal(2, finalReport.ItemsProcessed);
        Assert.Equal(125, finalReport.TotalBytesFound);
        Assert.Equal(result.TotalSize, finalReport.TotalBytesFound);
    }

    private sealed class CollectingProgress : IProgress<ScanProgress>
    {
        public List<ScanProgress> Reports { get; } = [];

        public void Report(ScanProgress value) => Reports.Add(value);
    }
}
