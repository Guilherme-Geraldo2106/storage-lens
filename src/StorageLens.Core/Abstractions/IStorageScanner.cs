using StorageLens.Core.Models;

namespace StorageLens.Core.Abstractions;

public interface IStorageScanner
{
    Task<ScanResult> ScanAsync(
        string rootPath,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
