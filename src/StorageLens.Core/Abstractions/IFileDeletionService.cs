using StorageLens.Core.Models;

namespace StorageLens.Core.Abstractions;

public interface IFileDeletionService
{
    Task<DeletionResult> DeleteAsync(
        IEnumerable<string> paths,
        DeletionMode mode,
        CancellationToken cancellationToken = default);
}
