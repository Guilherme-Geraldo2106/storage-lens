using StorageLens.Windows.Interop;

namespace StorageLens.Windows.Tests;

public class FileOperationInteropTests
{
    [Fact]
    public void FileOperationFactory_Create_OnStaThread_Succeeds()
    {
        Exception? captured = null;

        var thread = new Thread(() =>
        {
            try
            {
                var operation = FileOperationFactory.Create();
                operation.SetOperationFlags(FileOperationFlags.FOF_NOCONFIRMATION);
                FileOperationFactory.UninitializeCom();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(captured);
    }
}
