using StorageLens.Core.Models;
using StorageLens.Windows.Interop;
using StorageLens.Windows.Services;

namespace StorageLens.Windows.Tests;

public class FileDeletionServiceTests
{
    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"D:\")]
    public async Task DeleteAsync_RejectsDriveRoot(string path)
    {
        var service = new FileDeletionService();

        var result = await service.DeleteAsync([path], DeletionMode.RecycleBin);

        Assert.Single(result.ItemResults);
        Assert.False(result.ItemResults[0].Success);
        Assert.Contains("raiz de uma unidade", result.ItemResults[0].ErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, result.RecoveredBytes);
    }

    [Fact]
    public async Task DeleteAsync_DoesNotMarkSuccessBeforePerformOperations()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "StorageLensDelTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "delete-me.txt");
        await File.WriteAllTextAsync(filePath, new string('x', 32));

        try
        {
            if (!CanCreateShellItemOnStaThread(filePath))
            {
                Assert.True(true, "IShellItem indisponível neste ambiente; lógica coberta por DeletionResultBuilderTests.");
                return;
            }

            var service = new FileDeletionService();
            var result = await service.DeleteAsync([filePath], DeletionMode.Permanent);

            Assert.Single(result.ItemResults);
            Assert.True(result.ItemResults[0].Success, result.ItemResults[0].ErrorMessage);
            Assert.False(File.Exists(filePath));
            Assert.Equal(32, result.RecoveredBytes);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static bool CanCreateShellItemOnStaThread(string path)
    {
        var supported = false;

        var thread = new Thread(() =>
        {
            try
            {
                FileOperationFactory.Create();
                supported = ShellItemFactory.TryCreate(path, out _);
                FileOperationFactory.UninitializeCom();
            }
            catch
            {
                supported = false;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        return supported;
    }
}
