using System.Diagnostics;
using Microsoft.Extensions.Logging;
using StorageLens.Core.Abstractions;
using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public sealed class StorageScanner : IStorageScanner
{
    private const long ProgressReportIntervalMs = 100;

    private readonly IReparsePointDetector _reparsePointDetector;
    private readonly ILogger<StorageScanner> _logger;

    public StorageScanner(IReparsePointDetector reparsePointDetector, ILogger<StorageScanner> logger)
    {
        _reparsePointDetector = reparsePointDetector;
        _logger = logger;
    }

    public async Task<ScanResult> ScanAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoot = PathHelper.Normalize(rootPath);

        if (cancellationToken.IsCancellationRequested)
        {
            return new ScanResult
            {
                RootPath = normalizedRoot,
                Items = [],
                WasCancelled = true
            };
        }

        try
        {
            return await Task.Run(
                () => ScanCore(normalizedRoot, progress, cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new ScanResult
            {
                RootPath = normalizedRoot,
                Items = [],
                WasCancelled = true
            };
        }
    }

    internal ScanResult ScanCore(
        string normalizedRoot,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var items = new Dictionary<string, StorageItem>(StringComparer.OrdinalIgnoreCase);
        var stack = new Stack<DirectoryFrame>();

        var rootItem = CreateFolderItem(new DirectoryInfo(normalizedRoot), parentPath: string.Empty);
        items[normalizedRoot] = rootItem;
        stack.Push(new DirectoryFrame(normalizedRoot, IsExit: false));

        var itemsProcessed = 0;
        var directoriesProcessed = 0;
        var inaccessibleItems = 0;
        var reparsePointsSkipped = 0;
        var otherSkippedItems = 0;
        var totalBytes = 0L;
        var wasCancelled = false;
        var progressStopwatch = Stopwatch.StartNew();
        var lastProgressReportMs = 0L;
        var lastReportedPath = string.Empty;
        StorageItem? lastProcessedItem = null;

        var skippedItems = () => inaccessibleItems + reparsePointsSkipped + otherSkippedItems;

        void ReportProgressIfDue(bool force = false)
        {
            if (progress is null)
                return;

            var elapsedMs = progressStopwatch.ElapsedMilliseconds;
            if (!force && elapsedMs - lastProgressReportMs < ProgressReportIntervalMs)
                return;

            lastProgressReportMs = elapsedMs;
            progress.Report(new ScanProgress
            {
                CurrentPath = PathHelper.ToDisplayPath(lastReportedPath),
                ItemsProcessed = itemsProcessed,
                DirectoriesProcessed = directoriesProcessed,
                SkippedItems = skippedItems(),
                InaccessibleItems = inaccessibleItems,
                ReparsePointsSkipped = reparsePointsSkipped,
                OtherSkippedItems = otherSkippedItems,
                TotalBytesFound = totalBytes,
                IsComplete = false,
                LatestItem = lastProcessedItem
            });
        }

        try
        {
            while (stack.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var frame = stack.Pop();

                if (frame.IsExit)
                {
                    PropagateToParent(items, frame.Path);
                    continue;
                }

                var currentDir = frame.Path;
                directoriesProcessed++;

                if (ShouldSkipReparsePoint(currentDir, normalizedRoot))
                {
                    reparsePointsSkipped++;
                    continue;
                }

                DirectoryInfo directoryInfo;
                try
                {
                    directoryInfo = new DirectoryInfo(currentDir);
                }
                catch (Exception ex)
                {
                    inaccessibleItems++;
                    _logger.LogWarning(ex, "Pasta inacessível: {Path}", PathHelper.ToDisplayPath(currentDir));
                    MarkInaccessible(items, currentDir, ex.Message);
                    continue;
                }

                IEnumerable<FileSystemInfo> entries;
                try
                {
                    entries = directoryInfo.EnumerateFileSystemInfos(
                        "*",
                        new EnumerationOptions
                        {
                            IgnoreInaccessible = true,
                            RecurseSubdirectories = false,
                            ReturnSpecialDirectories = false
                        });
                }
                catch (Exception ex)
                {
                    inaccessibleItems++;
                    _logger.LogWarning(ex, "Pasta inacessível: {Path}", PathHelper.ToDisplayPath(currentDir));
                    MarkInaccessible(items, currentDir, ex.Message);
                    continue;
                }

                stack.Push(new DirectoryFrame(currentDir, IsExit: true));

                var childEntries = entries as IList<FileSystemInfo> ?? entries.ToList();
                for (var i = childEntries.Count - 1; i >= 0; i--)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var entry = childEntries[i];
                    string normalizedEntry;
                    FileAttributes attributes;

                    try
                    {
                        normalizedEntry = PathHelper.Normalize(entry.FullName);
                        attributes = entry.Attributes;
                    }
                    catch (Exception ex)
                    {
                        otherSkippedItems++;
                        _logger.LogDebug(ex, "Item ignorado: {Path}", entry.FullName);
                        continue;
                    }

                    if (IsReparsePoint(normalizedEntry, attributes))
                    {
                        reparsePointsSkipped++;
                        continue;
                    }

                    StorageItem? item = null;
                    try
                    {
                        if ((attributes & FileAttributes.Directory) != 0)
                        {
                            var dirEntry = entry as DirectoryInfo ?? new DirectoryInfo(normalizedEntry);
                            item = CreateFolderItem(dirEntry, currentDir);
                            items[normalizedEntry] = item;
                            stack.Push(new DirectoryFrame(normalizedEntry, IsExit: false));
                        }
                        else
                        {
                            var fileEntry = entry as FileInfo ?? new FileInfo(normalizedEntry);
                            item = CreateFileItem(fileEntry, currentDir);
                            items[normalizedEntry] = item;

                            if (items.TryGetValue(currentDir, out var folder))
                            {
                                folder.Size += item.Size;
                                folder.FileCount += 1;
                            }

                            totalBytes += item.Size;
                        }
                    }
                    catch (Exception ex)
                    {
                        otherSkippedItems++;
                        _logger.LogDebug(ex, "Item ignorado: {Path}", PathHelper.ToDisplayPath(normalizedEntry));
                        continue;
                    }

                    itemsProcessed++;
                    lastReportedPath = normalizedEntry;
                    lastProcessedItem = item;
                    ReportProgressIfDue();
                }
            }
        }
        catch (OperationCanceledException)
        {
            wasCancelled = true;
            while (stack.Count > 0)
            {
                var frame = stack.Pop();
                if (frame.IsExit)
                    PropagateToParent(items, frame.Path);
            }
        }

        var rootSize = items.TryGetValue(normalizedRoot, out var root) ? root.Size : 0;

        ValidateScanConsistency(items.Values);

        progress?.Report(new ScanProgress
        {
            CurrentPath = string.Empty,
            ItemsProcessed = itemsProcessed,
            DirectoriesProcessed = directoriesProcessed,
            SkippedItems = skippedItems(),
            InaccessibleItems = inaccessibleItems,
            ReparsePointsSkipped = reparsePointsSkipped,
            OtherSkippedItems = otherSkippedItems,
            TotalBytesFound = rootSize,
            IsComplete = true
        });

        return new ScanResult
        {
            RootPath = normalizedRoot,
            Items = items.Values.ToList(),
            TotalSize = rootSize,
            TotalItems = items.Count,
            SkippedItems = skippedItems(),
            InaccessibleItems = inaccessibleItems,
            ReparsePointsSkipped = reparsePointsSkipped,
            OtherSkippedItems = otherSkippedItems,
            WasCancelled = wasCancelled
        };
    }

    internal static void ValidateScanConsistency(IEnumerable<StorageItem> items)
    {
        var itemList = items as IReadOnlyList<StorageItem> ?? items.ToList();

        foreach (var folder in itemList.Where(i => i.ItemType == StorageItemType.Folder))
        {
            var directChildren = itemList
                .Where(i => string.Equals(i.ParentPath, folder.Path, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var expectedSize = directChildren.Sum(c => c.Size);
            var expectedFileCount = directChildren.Sum(c =>
                c.ItemType == StorageItemType.File ? 1 : c.FileCount);

            if (folder.Size != expectedSize)
            {
                throw new InvalidOperationException(
                    $"Inconsistência de tamanho em '{folder.Path}': esperado {expectedSize}, encontrado {folder.Size}.");
            }

            if (folder.FileCount != expectedFileCount)
            {
                throw new InvalidOperationException(
                    $"Inconsistência de contagem em '{folder.Path}': esperado {expectedFileCount}, encontrado {folder.FileCount}.");
            }
        }
    }

    private bool ShouldSkipReparsePoint(string path, string rootPath)
    {
        if (path.Equals(rootPath, StringComparison.OrdinalIgnoreCase))
            return false;

        return _reparsePointDetector.IsReparsePoint(path);
    }

    private bool IsReparsePoint(string path, FileAttributes attributes) =>
        _reparsePointDetector.IsReparsePoint(path, attributes)
        || (attributes & FileAttributes.ReparsePoint) != 0;

    internal static void PropagateToParent(Dictionary<string, StorageItem> items, string path)
    {
        if (!items.TryGetValue(path, out var folder))
            return;

        if (string.IsNullOrEmpty(folder.ParentPath))
            return;

        if (string.Equals(folder.Path, folder.ParentPath, StringComparison.OrdinalIgnoreCase))
            return;

        if (!items.TryGetValue(folder.ParentPath, out var parent))
            return;

        if (ReferenceEquals(parent, folder))
            return;

        parent.Size += folder.Size;
        parent.FileCount += folder.FileCount;
    }

    private static void MarkInaccessible(Dictionary<string, StorageItem> items, string path, string error)
    {
        if (items.TryGetValue(path, out var item))
        {
            item.IsAccessible = false;
            item.AccessError = error;
        }
    }

    private static StorageItem CreateFolderItem(DirectoryInfo directoryInfo, string parentPath)
    {
        var path = PathHelper.Normalize(directoryInfo.FullName);
        var displayPath = PathHelper.ToDisplayPath(path).TrimEnd('\\', '/');
        var name = directoryInfo.Name;
        if (string.IsNullOrEmpty(name))
            name = displayPath;

        return new StorageItem
        {
            Path = path,
            Name = name,
            ParentPath = parentPath,
            ItemType = StorageItemType.Folder,
            CreationTime = directoryInfo.CreationTime,
            LastWriteTime = directoryInfo.LastWriteTime,
            LastAccessTime = directoryInfo.LastAccessTime
        };
    }

    private static StorageItem CreateFileItem(FileInfo fileInfo, string parentPath) =>
        new()
        {
            Path = PathHelper.Normalize(fileInfo.FullName),
            Name = fileInfo.Name,
            ParentPath = parentPath,
            ItemType = StorageItemType.File,
            Size = fileInfo.Length,
            CreationTime = fileInfo.CreationTime,
            LastWriteTime = fileInfo.LastWriteTime,
            LastAccessTime = fileInfo.LastAccessTime
        };

    private readonly record struct DirectoryFrame(string Path, bool IsExit);
}
