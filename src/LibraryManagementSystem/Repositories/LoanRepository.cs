using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace LibraryManagementSystem.Repositories;

public class LoanRepository : ILoanRepository
{
    private readonly DatabaseContext _context;

    public LoanRepository(DatabaseContext context)
    {
        _context = context;
    }

    public async Task<int> BorrowAtomicallyAsync(Loan loan)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE Books SET CopiesAvailable=CopiesAvailable-1, UpdatedAt=SYSUTCDATETIME() WHERE Id=@id AND CopiesAvailable>0";
            update.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = loan.BookId;
            if (await update.ExecuteNonQueryAsync() != 1)
                throw new LibraryManagementSystem.Exceptions.BookNotAvailableException(loan.BookId, "Selected book");
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = @"INSERT INTO Loans (BookId, MemberId, BorrowDate, DueDate, Notes, CreatedAt)
                SELECT @bid, m.Id, @borrow, @due, @notes, SYSUTCDATETIME() FROM Members m
                WHERE m.Id=@mid AND m.IsActive=1 AND (SELECT COUNT(*) FROM Loans WHERE MemberId=m.Id AND IsReturned=0)<m.MaxBorrowLimit;
                SELECT CAST(SCOPE_IDENTITY() AS int);";
            insert.Parameters.Add("@bid", System.Data.SqlDbType.Int).Value = loan.BookId;
            insert.Parameters.Add("@mid", System.Data.SqlDbType.Int).Value = loan.MemberId;
            insert.Parameters.Add("@borrow", System.Data.SqlDbType.Date).Value = loan.BorrowDate;
            insert.Parameters.Add("@due", System.Data.SqlDbType.Date).Value = loan.DueDate;
            insert.Parameters.Add("@notes", System.Data.SqlDbType.NVarChar, -1).Value = loan.Notes ?? "";
            var result = await insert.ExecuteScalarAsync();
            if (result is null || result == DBNull.Value) throw new LibraryManagementSystem.Exceptions.ValidationException("Member is invalid, inactive, or at borrowing limit.");
            transaction.Commit();
            return Convert.ToInt32(result);
        }
        catch { transaction.Rollback(); throw; }
    }

    public async Task ReturnAtomicallyAsync(int loanId, int bookId, DateTime date, decimal fine, bool paid, string? notes)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var transaction = connection.BeginTransaction();
        try
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = "UPDATE Loans SET ReturnDate=@date, FineAmount=@fine, FinePaid=@paid, IsReturned=1, Notes=COALESCE(@notes,Notes), UpdatedAt=SYSUTCDATETIME() WHERE Id=@id AND BookId=@bid AND IsReturned=0";
            cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = loanId;
            cmd.Parameters.Add("@bid", System.Data.SqlDbType.Int).Value = bookId;
            cmd.Parameters.Add("@date", System.Data.SqlDbType.Date).Value = date;
            var amount = cmd.Parameters.Add("@fine", System.Data.SqlDbType.Decimal); amount.Precision=18; amount.Scale=2; amount.Value=fine;
            cmd.Parameters.Add("@paid", System.Data.SqlDbType.Int).Value = paid ? 1 : 0;
            cmd.Parameters.Add("@notes", System.Data.SqlDbType.NVarChar,-1).Value = string.IsNullOrEmpty(notes) ? DBNull.Value : notes;
            if (await cmd.ExecuteNonQueryAsync()!=1) throw new LibraryManagementSystem.Exceptions.ValidationException("Loan already returned or not found.");
            using var update = connection.CreateCommand(); update.Transaction=transaction;
            update.CommandText="UPDATE Books SET CopiesAvailable=CopiesAvailable+1, UpdatedAt=SYSUTCDATETIME() WHERE Id=@id AND CopiesAvailable<TotalCopies";
            update.Parameters.Add("@id", System.Data.SqlDbType.Int).Value=bookId;
            if (await update.ExecuteNonQueryAsync()!=1) throw new LibraryManagementSystem.Exceptions.ValidationException("Cannot update available copies.");
            transaction.Commit();
        }
        catch { transaction.Rollback(); throw; }
    }

    public async Task<Loan?> GetByIdAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        WHERE l.Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapLoan(reader);
        }
        return null;
    }

    public async Task<IReadOnlyList<Loan>> GetAllAsync()
    {
        var list = new List<Loan>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        ORDER BY l.BorrowDate DESC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapLoan(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<Loan>> GetActiveLoansAsync()
    {
        var list = new List<Loan>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        WHERE l.IsReturned = 0
        ORDER BY l.DueDate ASC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapLoan(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<Loan>> GetOverdueLoansAsync()
    {
        var list = new List<Loan>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        WHERE l.IsReturned = 0 AND CAST(l.DueDate AS date) < CAST(GETDATE() AS date)
        ORDER BY l.DueDate ASC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapLoan(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<Loan>> GetLoansByMemberIdAsync(int memberId)
    {
        var list = new List<Loan>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        WHERE l.MemberId = @mid
        ORDER BY l.BorrowDate DESC;";
        cmd.Parameters.Add("@mid", System.Data.SqlDbType.Int).Value = memberId;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapLoan(reader));
        }
        return list;
    }

    public async Task<IReadOnlyList<Loan>> SearchLoansAsync(string? query, LoanStatus? status = null)
    {
        var list = new List<Loan>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();

        var sql = @"
        SELECT l.*, b.Title AS BookTitle, b.ISBN AS BookISBN, m.FullName AS MemberName, m.Email AS MemberEmail
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Members m ON l.MemberId = m.Id
        WHERE 1=1";

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND (b.Title LIKE @q OR b.ISBN LIKE @q OR m.FullName LIKE @q OR m.Email LIKE @q)";
            cmd.Parameters.Add("@q", System.Data.SqlDbType.NVarChar, -1).Value = $"%{query.Trim()}%";
        }

        if (status.HasValue)
        {
            if (status.Value == LoanStatus.Active)
                sql += " AND l.IsReturned = 0 AND CAST(l.DueDate AS date) >= CAST(GETDATE() AS date)";
            else if (status.Value == LoanStatus.Overdue)
                sql += " AND l.IsReturned = 0 AND CAST(l.DueDate AS date) < CAST(GETDATE() AS date)";
            else if (status.Value == LoanStatus.Returned)
                sql += " AND l.IsReturned = 1";
        }

        sql += " ORDER BY l.BorrowDate DESC;";
        cmd.CommandText = sql;

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapLoan(reader));
        }
        return list;
    }

    public async Task<int> AddAsync(Loan loan)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        INSERT INTO Loans (BookId, MemberId, BorrowDate, DueDate, ReturnDate, FineAmount, FinePaid, IsReturned, Notes, CreatedAt)
        VALUES (@bid, @mid, @bdate, @ddate, @rdate, @fine, @paid, @ret, @notes, @created);
        SELECT CAST(SCOPE_IDENTITY() AS int);";

        cmd.Parameters.Add("@bid", System.Data.SqlDbType.Int).Value = loan.BookId;
        cmd.Parameters.Add("@mid", System.Data.SqlDbType.Int).Value = loan.MemberId;
        cmd.Parameters.Add("@bdate", System.Data.SqlDbType.Date).Value = loan.BorrowDate;
        cmd.Parameters.Add("@ddate", System.Data.SqlDbType.Date).Value = loan.DueDate;
        cmd.Parameters.Add("@rdate", System.Data.SqlDbType.Date).Value = loan.ReturnDate.HasValue ? (object)loan.ReturnDate.Value : (object)DBNull.Value;
        cmd.Parameters.Add("@fine", System.Data.SqlDbType.Decimal).Value = loan.FineAmount;
        cmd.Parameters.Add("@paid", System.Data.SqlDbType.Int).Value = loan.FinePaid ? 1 : 0;
        cmd.Parameters.Add("@ret", System.Data.SqlDbType.Int).Value = loan.IsReturned ? 1 : 0;
        cmd.Parameters.Add("@notes", System.Data.SqlDbType.NVarChar, -1).Value = loan.Notes ?? string.Empty;
        cmd.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var result = await cmd.ExecuteScalarAsync();
        var id = Convert.ToInt32(result);
        loan.Id = id;
        return id;
    }

    public async Task<bool> UpdateAsync(Loan loan)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        UPDATE Loans
        SET BookId = @bid, MemberId = @mid, BorrowDate = @bdate, DueDate = @ddate,
            ReturnDate = @rdate, FineAmount = @fine, FinePaid = @paid,
            IsReturned = @ret, Notes = @notes, UpdatedAt = @updated
        WHERE Id = @id;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = loan.Id;
        cmd.Parameters.Add("@bid", System.Data.SqlDbType.Int).Value = loan.BookId;
        cmd.Parameters.Add("@mid", System.Data.SqlDbType.Int).Value = loan.MemberId;
        cmd.Parameters.Add("@bdate", System.Data.SqlDbType.Date).Value = loan.BorrowDate;
        cmd.Parameters.Add("@ddate", System.Data.SqlDbType.Date).Value = loan.DueDate;
        cmd.Parameters.Add("@rdate", System.Data.SqlDbType.Date).Value = loan.ReturnDate.HasValue ? (object)loan.ReturnDate.Value : (object)DBNull.Value;
        cmd.Parameters.Add("@fine", System.Data.SqlDbType.Decimal).Value = loan.FineAmount;
        cmd.Parameters.Add("@paid", System.Data.SqlDbType.Int).Value = loan.FinePaid ? 1 : 0;
        cmd.Parameters.Add("@ret", System.Data.SqlDbType.Int).Value = loan.IsReturned ? 1 : 0;
        cmd.Parameters.Add("@notes", System.Data.SqlDbType.NVarChar, -1).Value = loan.Notes ?? string.Empty;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Loans WHERE Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> RecordReturnAsync(int loanId, DateTime returnDate, decimal fineAmount, bool finePaid)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        UPDATE Loans
        SET ReturnDate = @rdate, FineAmount = @fine, FinePaid = @paid, IsReturned = 1, UpdatedAt = @updated
        WHERE Id = @id;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = loanId;
        cmd.Parameters.Add("@rdate", System.Data.SqlDbType.Date).Value = returnDate;
        cmd.Parameters.Add("@fine", System.Data.SqlDbType.Decimal).Value = fineAmount;
        cmd.Parameters.Add("@paid", System.Data.SqlDbType.Int).Value = finePaid ? 1 : 0;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> UpdateFineAsync(int loanId, decimal fineAmount)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
        UPDATE Loans
        SET FineAmount = @fine, UpdatedAt = @updated
        WHERE Id = @id;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = loanId;
        cmd.Parameters.Add("@fine", System.Data.SqlDbType.Decimal).Value = fineAmount;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<LibraryStats> GetLibraryStatsAsync()
    {
        var stats = new LibraryStats();
        using var connection = await _context.OpenConnectionAsync();

        // Books count & copies
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(TotalCopies), 0), COALESCE(SUM(CopiesAvailable), 0) FROM Books;";
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                stats.TotalBooks = reader.GetInt32(0);
                stats.TotalCopies = reader.GetInt32(1);
                stats.AvailableCopies = reader.GetInt32(2);
                stats.BorrowedCopies = stats.TotalCopies - stats.AvailableCopies;
            }
        }

        // Members count
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT COUNT(*), COALESCE(SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END), 0) FROM Members;";
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                stats.TotalMembers = reader.GetInt32(0);
                stats.ActiveMembers = reader.GetInt32(1);
            }
        }

        // Active and Overdue Loans & Fines
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
            SELECT 
                COALESCE(SUM(CASE WHEN IsReturned = 0 THEN 1 ELSE 0 END), 0) AS ActiveLoans,
                COALESCE(SUM(CASE WHEN IsReturned = 0 AND CAST(DueDate AS date) < CAST(GETDATE() AS date) THEN 1 ELSE 0 END), 0) AS OverdueLoans,
                COALESCE(SUM(FineAmount), 0.0) AS TotalFinesAccrued,
                COALESCE(SUM(CASE WHEN FinePaid = 1 THEN FineAmount ELSE 0.0 END), 0.0) AS TotalFinesCollected
            FROM Loans;";

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                stats.ActiveLoans = reader.GetInt32(0);
                stats.OverdueLoans = reader.GetInt32(1);
                stats.TotalFinesAccrued = reader.GetDecimal(2);
                stats.TotalFinesCollected = reader.GetDecimal(3);
            }
        }

        // Books by Category
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT Category, COUNT(*) FROM Books GROUP BY Category ORDER BY COUNT(*) DESC;";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                stats.BooksByCategory[reader.GetString(0)] = reader.GetInt32(1);
            }
        }

        // Top 5 Borrowed Books
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
            SELECT TOP (5) b.Title, b.Author, b.Category, COUNT(l.Id) AS BorrowCount
            FROM Loans l
            JOIN Books b ON l.BookId = b.Id
            GROUP BY b.Id, b.Title, b.Author, b.Category
            ORDER BY BorrowCount DESC;";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                stats.TopBorrowedBooks.Add(new TopBookStat
                {
                    Title = reader.GetString(0),
                    Author = reader.GetString(1),
                    Category = reader.GetString(2),
                    BorrowCount = reader.GetInt32(3)
                });
            }
        }

        // Monthly Loan Trends (last 6 months)
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
            SELECT CONVERT(char(7), BorrowDate, 120) AS MonthYear, COUNT(*) 
            FROM Loans 
            WHERE BorrowDate >= DATEADD(month, -5, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
            GROUP BY CONVERT(char(7), BorrowDate, 120)
            ORDER BY MonthYear ASC;";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var month = reader.GetString(0);
                stats.MonthlyLoanTrends[month] = reader.GetInt32(1);
            }
        }

        return stats;
    }

    private static Loan MapLoan(SqlDataReader reader)
    {
        return new Loan
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            BookId = reader.GetInt32(reader.GetOrdinal("BookId")),
            MemberId = reader.GetInt32(reader.GetOrdinal("MemberId")),
            BorrowDate = reader.GetDateTime(reader.GetOrdinal("BorrowDate")),
            DueDate = reader.GetDateTime(reader.GetOrdinal("DueDate")),
            ReturnDate = reader.IsDBNull(reader.GetOrdinal("ReturnDate")) ? null : reader.GetDateTime(reader.GetOrdinal("ReturnDate")),
            FineAmount = reader.GetDecimal(reader.GetOrdinal("FineAmount")),
            FinePaid = reader.GetInt32(reader.GetOrdinal("FinePaid")) == 1,
            IsReturned = reader.GetInt32(reader.GetOrdinal("IsReturned")) == 1,
            Notes = reader.IsDBNull(reader.GetOrdinal("Notes")) ? "" : reader.GetString(reader.GetOrdinal("Notes")),
            BookTitle = reader.IsDBNull(reader.GetOrdinal("BookTitle")) ? "" : reader.GetString(reader.GetOrdinal("BookTitle")),
            BookISBN = reader.IsDBNull(reader.GetOrdinal("BookISBN")) ? "" : reader.GetString(reader.GetOrdinal("BookISBN")),
            MemberName = reader.IsDBNull(reader.GetOrdinal("MemberName")) ? "" : reader.GetString(reader.GetOrdinal("MemberName")),
            MemberEmail = reader.IsDBNull(reader.GetOrdinal("MemberEmail")) ? "" : reader.GetString(reader.GetOrdinal("MemberEmail")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : (reader.GetDateTime(reader.GetOrdinal("UpdatedAt")))
        };
    }
}
