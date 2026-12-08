using LibraryManagementSystem.Repositories;
using LibraryManagementSystem.Models;
namespace LibraryManagementSystem.Services;

public static class InventoryAudit
{
    public static async Task<string> RunAsync(IBookRepository repository, IProgress<int> progress, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var books = await repository.GetAllAsync();
        return await Task.Run(() => AnalyzeAsync(books, progress, token), token);
    }
    public static async Task<string> AnalyzeAsync(IReadOnlyList<Book> books, IProgress<int> progress, CancellationToken token)
    {
        int available = 0, total = 0, invalid = 0, missing = 0;
        var isbn = new HashSet<string>(StringComparer.OrdinalIgnoreCase); int duplicates = 0;
        progress.Report(0);
        for (int i = 0; i < books.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            var book = books[i]; total += book.TotalCopies; available += book.CopiesAvailable;
            if (book.CopiesAvailable < 0 || book.CopiesAvailable > book.TotalCopies) invalid++;
            if (string.IsNullOrWhiteSpace(book.ISBN)) missing++; else if (!isbn.Add(book.ISBN)) duplicates++;
            progress.Report((i + 1) * 100 / books.Count);
            // Small cancellable pacing interval for observable classroom progress on the small seeded catalog.
            await Task.Delay(120, token).ConfigureAwait(false);
        }
        token.ThrowIfCancellationRequested(); progress.Report(100);
        return $"INVENTORY AUDIT: Titles={books.Count}, Copies={total}, Available={available}, Invalid counts={invalid}, Missing ISBN={missing}, Duplicate ISBN={duplicates}";
    }
}
