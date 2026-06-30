using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class ByteFormatterTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1073741824, "1 GB")]
    public void Format_ReturnsExpectedValues(long bytes, string expected)
    {
        var result = ByteFormatter.Format(bytes);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void FormatPercentage_ReturnsFormattedValue()
    {
        Assert.Equal("42.5%", ByteFormatter.FormatPercentage(42.5));
    }
}
