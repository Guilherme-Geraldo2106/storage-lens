using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class PathHelperTests
{
    [Fact]
    public void IsDirectChild_ReturnsFalse_WhenParentIsEmpty()
    {
        Assert.False(PathHelper.IsDirectChild(string.Empty, @"C:\Test\file.txt"));
    }

    [Fact]
    public void IsDirectChild_ReturnsFalse_WhenPathsAreIdentical()
    {
        Assert.False(PathHelper.IsDirectChild(@"C:\", @"C:\"));
    }

    [Fact]
    public void IsDirectChild_ReturnsTrue_ForDriveRootChild()
    {
        Assert.True(PathHelper.IsDirectChild(@"C:\", @"C:\Users"));
    }

    [Fact]
    public void IsDirectChild_ReturnsTrue_ForImmediateFileChild()
    {
        Assert.True(PathHelper.IsDirectChild(@"C:\Users", @"C:\Users\arquivo.txt"));
    }

    [Fact]
    public void IsDirectChild_ReturnsFalse_ForNestedFileChild()
    {
        Assert.False(PathHelper.IsDirectChild(@"C:\Users", @"C:\Users\Teste\arquivo.txt"));
    }

    [Fact]
    public void IsDirectChild_ReturnsTrue_ForImmediateChild()
    {
        var parent = Path.GetTempPath().TrimEnd('\\');
        var child = Path.Combine(parent, "child.txt");

        Assert.True(PathHelper.IsDirectChild(parent, child));
    }

    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"C:")]
    [InlineData(@"D:\")]
    public void IsDriveRoot_ReturnsTrue_ForDriveRoots(string path)
    {
        Assert.True(PathHelper.IsDriveRoot(path));
    }

    [Fact]
    public void IsDriveRoot_ReturnsFalse_ForRegularFolder()
    {
        Assert.False(PathHelper.IsDriveRoot(@"C:\Users"));
    }
}
