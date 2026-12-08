using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
namespace LibraryManagementSystem.Tests;
[TestClass]
public class InventoryAuditTests
{
    private sealed class Reporter : IProgress<int>
    {
        public List<int> Values = new();
        public void Report(int value) => Values.Add(value);
    }
    [TestMethod]
    public async Task AuditReportsActualCountsAndProgress()
    {
        var reporter = new Reporter();
        var books = new[] { new Book { ISBN = "A", TotalCopies = 3, CopiesAvailable = 2 }, new Book { ISBN = "A", TotalCopies = 1, CopiesAvailable = 2 } };
        var result = await InventoryAudit.AnalyzeAsync(books, reporter, CancellationToken.None);
        Assert.IsTrue(result.Contains("Titles=2, Copies=4, Available=4, Invalid counts=1"));
        Assert.IsTrue(result.Contains("Duplicate ISBN=1"));
        Assert.AreEqual(100, reporter.Values.Last());
    }
    [TestMethod]
    public async Task AuditCanBeCancelled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        try { await InventoryAudit.AnalyzeAsync(new[] { new Book() }, new Reporter(), cts.Token); Assert.Fail("Expected cancellation"); }
        catch (OperationCanceledException) { }
    }
}
