using StorageLens.Core.Models;

namespace StorageLens.Core.Services;

public static class DeletionResultBuilder
{
    public sealed record PendingDeletion(string Path, long Size);

    public static (IReadOnlyList<DeletionItemResult> Results, long RecoveredBytes) BuildResults(
        IReadOnlyList<PendingDeletion> pending,
        bool wasAborted,
        Func<string, bool> pathExists)
    {
        var results = new List<DeletionItemResult>(pending.Count);
        var recoveredBytes = 0L;

        foreach (var item in pending)
        {
            if (wasAborted)
            {
                results.Add(new DeletionItemResult
                {
                    Path = item.Path,
                    Success = false,
                    ErrorMessage = "Operação cancelada."
                });
                continue;
            }

            var stillExists = pathExists(item.Path);
            if (stillExists)
            {
                results.Add(new DeletionItemResult
                {
                    Path = item.Path,
                    Success = false,
                    ErrorMessage = "O item ainda existe após a exclusão."
                });
                continue;
            }

            results.Add(new DeletionItemResult
            {
                Path = item.Path,
                Success = true
            });
            recoveredBytes += item.Size;
        }

        return (results, recoveredBytes);
    }

    public static long CalculateUnaccountedBytes(long driveUsedBytes, long analyzedBytes) =>
        Math.Max(0, driveUsedBytes - analyzedBytes);
}
