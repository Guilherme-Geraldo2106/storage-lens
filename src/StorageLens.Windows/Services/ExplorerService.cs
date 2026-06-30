using System.Diagnostics;
using StorageLens.Core.Abstractions;
using StorageLens.Core.Services;

namespace StorageLens.Windows.Services;

public sealed class ExplorerService : IExplorerService
{
    public void OpenInExplorer(string path, bool selectItem)
    {
        var displayPath = PathHelper.ToDisplayPath(path);

        if (!File.Exists(displayPath) && !Directory.Exists(displayPath))
            throw new FileNotFoundException("O caminho não foi encontrado.", displayPath);

        if (selectItem && (File.Exists(displayPath) || !Directory.Exists(displayPath)))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{displayPath}\"",
                UseShellExecute = true
            });
        }
        else
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = displayPath,
                UseShellExecute = true
            });
        }
    }

    public void CopyToClipboard(string text)
    {
        System.Windows.Clipboard.SetText(text);
    }
}
