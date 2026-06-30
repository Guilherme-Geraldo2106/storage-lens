using System.Runtime.InteropServices;
using StorageLens.Core.Abstractions;
using StorageLens.Core.Models;
using StorageLens.Core.Services;
using StorageLens.Windows.Interop;

namespace StorageLens.Windows.Services;

public sealed class FileDeletionService : IFileDeletionService
{
    public Task<DeletionResult> DeleteAsync(
        IEnumerable<string> paths,
        DeletionMode mode,
        CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<DeletionResult>();

        var thread = new Thread(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                tcs.SetResult(DeleteCore(paths, mode, cancellationToken));
            }
            catch (OperationCanceledException)
            {
                tcs.SetCanceled(cancellationToken);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        return tcs.Task;
    }

    private static DeletionResult DeleteCore(
        IEnumerable<string> paths,
        DeletionMode mode,
        CancellationToken cancellationToken)
    {
        var pathList = paths
            .Select(p => PathHelper.ToDisplayPath(PathHelper.Normalize(p)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var results = new List<DeletionItemResult>();
        var pending = new List<DeletionResultBuilder.PendingDeletion>();
        var shellItems = new List<IShellItem>();

        IFileOperation? fileOperation = null;
        var wasAborted = false;

        try
        {
            fileOperation = FileOperationFactory.Create();
            fileOperation.SetOperationFlags(GetOperationFlags(mode));

            foreach (var path in pathList)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (PathHelper.IsDriveRoot(path))
                {
                    results.Add(new DeletionItemResult
                    {
                        Path = path,
                        Success = false,
                        ErrorMessage = "Não é permitido excluir a raiz de uma unidade."
                    });
                    continue;
                }

                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    results.Add(new DeletionItemResult
                    {
                        Path = path,
                        Success = false,
                        Ignored = true,
                        ErrorMessage = "Item não encontrado."
                    });
                    continue;
                }

                try
                {
                    var size = GetItemSize(path);
                    var shellItem = ShellItemFactory.Create(path);
                    shellItems.Add(shellItem);
                    fileOperation.DeleteItem(shellItem, IntPtr.Zero);
                    pending.Add(new DeletionResultBuilder.PendingDeletion(path, size));
                }
                catch (COMException ex)
                {
                    results.Add(new DeletionItemResult
                    {
                        Path = path,
                        Success = false,
                        ErrorMessage = GetFriendlyError(ex)
                    });
                }
                catch (UnauthorizedAccessException ex)
                {
                    results.Add(new DeletionItemResult
                    {
                        Path = path,
                        Success = false,
                        ErrorMessage = ex.Message
                    });
                }
                catch (Exception ex)
                {
                    results.Add(new DeletionItemResult
                    {
                        Path = path,
                        Success = false,
                        ErrorMessage = ex.Message
                    });
                }
            }

            if (pending.Count > 0)
            {
                fileOperation.PerformOperations();
                wasAborted = fileOperation.GetAnyOperationsAborted();

                var (pendingResults, recoveredBytes) = DeletionResultBuilder.BuildResults(
                    pending,
                    wasAborted,
                    p => File.Exists(p) || Directory.Exists(p));

                results.AddRange(pendingResults);

                return new DeletionResult
                {
                    ItemResults = results,
                    RecoveredBytes = recoveredBytes
                };
            }
        }
        finally
        {
            foreach (var shellItem in shellItems)
                Marshal.ReleaseComObject(shellItem);

            if (fileOperation is not null)
                Marshal.ReleaseComObject(fileOperation);

            FileOperationFactory.UninitializeCom();
        }

        return new DeletionResult
        {
            ItemResults = results,
            RecoveredBytes = 0
        };
    }

    private static FileOperationFlags GetOperationFlags(DeletionMode mode)
    {
        var flags = FileOperationFlags.FOF_NOCONFIRMATION
                    | FileOperationFlags.FOF_NOERRORUI
                    | FileOperationFlags.FOF_SILENT;

        if (mode == DeletionMode.RecycleBin)
            flags |= FileOperationFlags.FOFX_RECYCLEONDELETE;

        return flags;
    }

    private static long GetItemSize(string path)
    {
        try
        {
            if (File.Exists(path))
                return new FileInfo(path).Length;

            return 0;
        }
        catch
        {
            return 0;
        }
    }

    private static string GetFriendlyError(COMException ex) =>
        ex.HResult switch
        {
            unchecked((int)0x80270000) => "Operação cancelada.",
            unchecked((int)0x80070005) => "Acesso negado. Verifique as permissões do item.",
            unchecked((int)0x80070002) => "Item não encontrado.",
            _ => ex.Message
        };
}
