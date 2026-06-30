using StorageLens.Core.Models;
using StorageLens.Core.Services;

namespace StorageLens.Core.Tests;

public class DeletionResultBuilderTests
{
    [Fact]
    public void CalculateUnaccountedBytes_NeverReturnsNegative()
    {
        Assert.Equal(0, DeletionResultBuilder.CalculateUnaccountedBytes(100, 200));
        Assert.Equal(0, DeletionResultBuilder.CalculateUnaccountedBytes(100, 100));
        Assert.Equal(50, DeletionResultBuilder.CalculateUnaccountedBytes(150, 100));
    }

    [Fact]
    public void BuildResults_MarksSuccessOnlyWhenPathNoLongerExists()
    {
        var pending = new[]
        {
            new DeletionResultBuilder.PendingDeletion(@"C:\temp\a.txt", 100),
            new DeletionResultBuilder.PendingDeletion(@"C:\temp\b.txt", 50)
        };

        var (results, recovered) = DeletionResultBuilder.BuildResults(
            pending,
            wasAborted: false,
            pathExists: p => p.EndsWith("b.txt", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(1, results.Count(r => r.Success));
        Assert.Equal(100, recovered);
        Assert.True(results.First(r => r.Path.EndsWith("a.txt")).Success);
        Assert.False(results.First(r => r.Path.EndsWith("b.txt")).Success);
    }

    [Fact]
    public void BuildResults_MarksAllAsFailed_WhenAborted()
    {
        var pending = new[]
        {
            new DeletionResultBuilder.PendingDeletion(@"C:\temp\a.txt", 100)
        };

        var (results, recovered) = DeletionResultBuilder.BuildResults(
            pending,
            wasAborted: true,
            _ => false);

        Assert.All(results, r => Assert.False(r.Success));
        Assert.Equal(0, recovered);
        Assert.Contains(results, r => r.ErrorMessage == "Operação cancelada.");
    }
}
