namespace StorageLens.Core.Abstractions;

public interface IExplorerService
{
    void OpenInExplorer(string path, bool selectItem);
    void CopyToClipboard(string text);
}
