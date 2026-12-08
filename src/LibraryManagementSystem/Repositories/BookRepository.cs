using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace LibraryManagementSystem.Repositories;

public class BookRepository : IBookRepository
{
    private readonly DatabaseContext _context;

    public BookRepository(DatabaseContext context)
    {
        _context = context;
    }

    public async Task<Book?> GetByIdAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Books WHERE Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapBook(reader);
        }
        return null;
    }

    public async Task<Book?> GetByIsbnAsync(string isbn)
    {
        if (string.IsNullOrWhiteSpace(isbn)) return null;
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Books WHERE ISBN = @isbn;";
        cmd.Parameters.Add("@isbn", System.Data.SqlDbType.NVarChar, 50).Value = isbn.Trim();

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapBook(reader);
        }
        return null;
    }

    public async Task<IReadOnlyList<Book>> GetAllAsync()
    {
        var list = new List<Book>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Books ORDER BY Title ASC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapBook(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<Book>> SearchAsync(string? query, string? category = null, bool availableOnly = false)
    {
        var list = new List<Book>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();

        var sql = "SELECT * FROM Books WHERE 1=1";

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (Title LIKE @q OR Author LIKE @q OR ISBN LIKE @q OR Description LIKE @q)";
            cmd.Parameters.Add("@q", System.Data.SqlDbType.NVarChar, -1).Value = $"%{query.Trim()}%";
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "All Categories")
        {
            sql += " AND Category = @c";
            cmd.Parameters.Add("@c", System.Data.SqlDbType.NVarChar, 150).Value = category;
        }

        if (availableOnly)
        {
            sql += " AND CopiesAvailable > 0";
        }

        sql += " ORDER BY Title ASC;";
        cmd.CommandText = sql;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapBook(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<string>> GetAllCategoriesAsync()
    {
        var categories = new List<string>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT Category FROM Books ORDER BY Category ASC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(reader.GetString(0));
        }
        return categories;
    }

    public async Task<int> AddAsync(Book book)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        INSERT INTO Books (Title, Author, ISBN, Category, PublicationYear, TotalCopies, CopiesAvailable, LocationRack, Description, CreatedAt)
        VALUES (@t, @a, @i, @c, @y, @tot, @avail, @loc, @d, @created);
        SELECT CAST(SCOPE_IDENTITY() AS int);";

        cmd.Parameters.Add("@t", System.Data.SqlDbType.NVarChar, 300).Value = book.Title;
        cmd.Parameters.Add("@a", System.Data.SqlDbType.NVarChar, 200).Value = book.Author;
        cmd.Parameters.Add("@i", System.Data.SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(book.ISBN) ? DBNull.Value : book.ISBN.Trim();
        cmd.Parameters.Add("@c", System.Data.SqlDbType.NVarChar, 150).Value = book.Category;
        cmd.Parameters.Add("@y", System.Data.SqlDbType.Int).Value = book.PublicationYear;
        cmd.Parameters.Add("@tot", System.Data.SqlDbType.Int).Value = book.TotalCopies;
        cmd.Parameters.Add("@avail", System.Data.SqlDbType.Int).Value = book.CopiesAvailable;
        cmd.Parameters.Add("@loc", System.Data.SqlDbType.NVarChar, 100).Value = book.LocationRack ?? string.Empty;
        cmd.Parameters.Add("@d", System.Data.SqlDbType.NVarChar, -1).Value = book.Description ?? string.Empty;
        cmd.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var result = await cmd.ExecuteScalarAsync();
        var id = Convert.ToInt32(result);
        book.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Book book)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        UPDATE Books
        SET Title = @t, Author = @a, ISBN = @i, Category = @c, PublicationYear = @y,
            TotalCopies = @tot, CopiesAvailable = @avail, LocationRack = @loc,
            Description = @d, UpdatedAt = @updated
        WHERE Id = @id;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = book.Id;
        cmd.Parameters.Add("@t", System.Data.SqlDbType.NVarChar, 300).Value = book.Title;
        cmd.Parameters.Add("@a", System.Data.SqlDbType.NVarChar, 200).Value = book.Author;
        cmd.Parameters.Add("@i", System.Data.SqlDbType.NVarChar, 50).Value = string.IsNullOrWhiteSpace(book.ISBN) ? DBNull.Value : book.ISBN.Trim();
        cmd.Parameters.Add("@c", System.Data.SqlDbType.NVarChar, 150).Value = book.Category;
        cmd.Parameters.Add("@y", System.Data.SqlDbType.Int).Value = book.PublicationYear;
        cmd.Parameters.Add("@tot", System.Data.SqlDbType.Int).Value = book.TotalCopies;
        cmd.Parameters.Add("@avail", System.Data.SqlDbType.Int).Value = book.CopiesAvailable;
        cmd.Parameters.Add("@loc", System.Data.SqlDbType.NVarChar, 100).Value = book.LocationRack ?? string.Empty;
        cmd.Parameters.Add("@d", System.Data.SqlDbType.NVarChar, -1).Value = book.Description ?? string.Empty;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Books WHERE Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> AdjustCopiesAvailableAsync(int bookId, int delta)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        UPDATE Books
        SET CopiesAvailable = CopiesAvailable + @delta, UpdatedAt = @updated
        WHERE Id = @id AND CopiesAvailable + @delta >= 0 AND CopiesAvailable + @delta <= TotalCopies;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = bookId;
        cmd.Parameters.Add("@delta", System.Data.SqlDbType.Int).Value = delta;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static Book MapBook(SqlDataReader reader)
    {
        return new Book
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Title = reader.GetString(reader.GetOrdinal("Title")),
            Author = reader.GetString(reader.GetOrdinal("Author")),
            ISBN = reader.IsDBNull(reader.GetOrdinal("ISBN")) ? string.Empty : reader.GetString(reader.GetOrdinal("ISBN")),
            Category = reader.GetString(reader.GetOrdinal("Category")),
            PublicationYear = reader.GetInt32(reader.GetOrdinal("PublicationYear")),
            TotalCopies = reader.GetInt32(reader.GetOrdinal("TotalCopies")),
            CopiesAvailable = reader.GetInt32(reader.GetOrdinal("CopiesAvailable")),
            LocationRack = reader.IsDBNull(reader.GetOrdinal("LocationRack")) ? "" : reader.GetString(reader.GetOrdinal("LocationRack")),
            Description = reader.IsDBNull(reader.GetOrdinal("Description")) ? "" : reader.GetString(reader.GetOrdinal("Description")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : (reader.GetDateTime(reader.GetOrdinal("UpdatedAt")))
        };
    }
}
