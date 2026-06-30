using StorageLens.Core.Abstractions;
using StorageLens.Core.Models;

namespace StorageLens.Core.Tests.Fakes;

public sealed class FakeFileDeletionService : IFileDeletionService
{
    public List<(IReadOnlyList<string> Paths, DeletionMode Mode)> Calls { get; } = [];

    public Task<DeletionResult> DeleteAsync(
        IEnumerable<string> paths,
        DeletionMode mode,
        CancellationToken cancellationToken = default)
    {
        var pathList = paths.ToList();
        Calls.Add((pathList, mode));

        return Task.FromResult(new DeletionResult
        {
            ItemResults = pathList.Select(p => new DeletionItemResult
            {
                Path = p,
                Success = true
            }).ToList(),
            RecoveredBytes = 0
        });
    }
}
