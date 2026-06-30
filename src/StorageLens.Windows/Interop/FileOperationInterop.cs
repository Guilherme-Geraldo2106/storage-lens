using System.Runtime.InteropServices;

namespace StorageLens.Windows.Interop;

[Flags]
internal enum FileOperationFlags : uint
{
    FOF_SILENT = 0x0004,
    FOF_NOCONFIRMATION = 0x0010,
    FOF_NOERRORUI = 0x0400,
    FOFX_RECYCLEONDELETE = 0x01000000
}

[ComImport]
[Guid("43826D1E-E718-42EE-B5E9-CE9FE1BC03B1")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IShellItem
{
    void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
    void GetParent(out IShellItem ppsi);
    void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
    void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
    void Compare(IShellItem psi, uint hint, out int piOrder);
}

[ComImport]
[Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IFileOperation
{
    void Advise(IntPtr pfops, out uint pdwCookie);
    void Unadvise(uint dwCookie);
    void SetOperationFlags(FileOperationFlags dwOperationFlags);
    void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string pszMessage);
    void SetProgressDialog(IntPtr popd);
    void SetProperties(IntPtr pproparray);
    void SetOwnerWindow(IntPtr hwndOwner);
    void ApplyPropertiesToItem(IShellItem psiItem);
    void ApplyPropertiesToItems(IntPtr pUnkItems);
    void RenameItem(IShellItem psiItem, [MarshalAs(UnmanagedType.LPWStr)] string pszNewName, IntPtr pfopsItem);
    void RenameItems(IntPtr pUnkItems, [MarshalAs(UnmanagedType.LPWStr)] string pszNewName);
    void MoveItem(IShellItem psiItem, IShellItem psiDestinationFolder, [MarshalAs(UnmanagedType.LPWStr)] string pszNewName, IntPtr pfopsItem);
    void MoveItems(IntPtr punkItems, IShellItem psiDestinationFolder);
    void CopyItem(IShellItem psiItem, IShellItem psiDestinationFolder, [MarshalAs(UnmanagedType.LPWStr)] string pszCopyName, IntPtr pfopsItem);
    void CopyItems(IntPtr punkItems, IShellItem psiDestinationFolder);
    void DeleteItem(IShellItem psiItem, IntPtr pfopsItem);
    void DeleteItems(IntPtr punkItems);
    void NewItem(IShellItem psiDestinationFolder, uint dwFileAttributes, [MarshalAs(UnmanagedType.LPWStr)] string pszName, [MarshalAs(UnmanagedType.LPWStr)] string pszTemplateName, IntPtr pfopsItem);
    void PerformOperations();
    [return: MarshalAs(UnmanagedType.Bool)]
    bool GetAnyOperationsAborted();
}

[ComImport]
[Guid("3AD05575-8857-4850-9277-11B85BDB8E09")]
[ClassInterface(ClassInterfaceType.None)]
internal class FileOperation;

internal static class ShellItemFactory
{
    private static readonly Guid ShellItemGuid = new("43826D1E-E718-42EE-B5E9-CE9FE1BC03B1");

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int SHCreateItemFromParsingName(
        [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
        IntPtr pbc,
        [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem? ppv);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ILCreateFromPath(string pszPath);

    [DllImport("shell32.dll")]
    private static extern void ILFree(IntPtr pidl);

    [DllImport("shell32.dll")]
    private static extern int SHCreateItemFromIDList(IntPtr pidl, ref Guid riid, out IntPtr ppv);

    public static bool TryCreate(string path, out IShellItem? shellItem)
    {
        shellItem = null;

        try
        {
            shellItem = Create(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static IShellItem Create(string path)
    {
        var iid = ShellItemGuid;
        var hr = SHCreateItemFromParsingName(path, IntPtr.Zero, iid, out var item);
        if (hr == 0 && item is not null)
            return item;

        var pidl = ILCreateFromPath(path);
        if (pidl == IntPtr.Zero)
            Marshal.ThrowExceptionForHR(hr != 0 ? hr : unchecked((int)0x80070002));

        try
        {
            hr = SHCreateItemFromIDList(pidl, ref iid, out var itemPtr);
            if (hr != 0)
                Marshal.ThrowExceptionForHR(hr);

            try
            {
                return (IShellItem)Marshal.GetObjectForIUnknown(itemPtr)!;
            }
            finally
            {
                Marshal.Release(itemPtr);
            }
        }
        finally
        {
            ILFree(pidl);
        }
    }
}

internal static class FileOperationFactory
{
    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr reserved, uint coInit);

    [DllImport("ole32.dll")]
    private static extern void CoUninitialize();

    private const uint CoInitApartmentThreaded = 0x2;

    public static IFileOperation Create()
    {
        CoInitializeEx(IntPtr.Zero, CoInitApartmentThreaded);
        return (IFileOperation)new FileOperation();
    }

    public static void UninitializeCom() => CoUninitialize();
}
