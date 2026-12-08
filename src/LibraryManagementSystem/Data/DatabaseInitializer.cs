using LibraryManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace LibraryManagementSystem.Data;

public class DatabaseInitializer
{
    private readonly DatabaseContext _context;

    public DatabaseInitializer(DatabaseContext context)
    {
        _context = context;
    }

    public async Task InitializeAsync()
    {
        await _context.EnsureDatabaseAsync();
        using var connection = await _context.OpenConnectionAsync();

        using (var createCmd = connection.CreateCommand())
        {
            createCmd.CommandText = SchemaSql;
            await createCmd.ExecuteNonQueryAsync();
        }
        await SeedDefaultDataAsync(connection);
        await SeedUsersAsync(connection);
    }
    internal const string SchemaSql = @"
        IF OBJECT_ID(N'Books', N'U') IS NULL CREATE TABLE Books (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Title NVARCHAR(300) NOT NULL,
            Author NVARCHAR(200) NOT NULL,
            ISBN NVARCHAR(50) NULL,
            Category NVARCHAR(150) NOT NULL,
            PublicationYear INT NOT NULL,
            TotalCopies INT NOT NULL,
            CopiesAvailable INT NOT NULL,
            LocationRack NVARCHAR(100),
            Description NVARCHAR(MAX),
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF OBJECT_ID(N'Members', N'U') IS NULL CREATE TABLE Members (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            FullName NVARCHAR(200) NOT NULL,
            Email NVARCHAR(254) NOT NULL UNIQUE,
            PhoneNumber NVARCHAR(50),
            MembershipType NVARCHAR(50) NOT NULL,
            MembershipDate DATE NOT NULL,
            MaxBorrowLimit INT NOT NULL,
            IsActive INT NOT NULL DEFAULT 1,
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF OBJECT_ID(N'Loans', N'U') IS NULL CREATE TABLE Loans (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            BookId INT NOT NULL,
            MemberId INT NOT NULL,
            BorrowDate DATE NOT NULL,
            DueDate DATE NOT NULL,
            ReturnDate DATE,
            FineAmount DECIMAL(18,2) NOT NULL DEFAULT 0.0,
            FinePaid INT NOT NULL DEFAULT 0,
            IsReturned INT NOT NULL DEFAULT 0,
            Notes NVARCHAR(MAX),
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7),
            FOREIGN KEY (BookId) REFERENCES Books(Id),
            FOREIGN KEY (MemberId) REFERENCES Members(Id)
        );

        IF OBJECT_ID(N'Settings', N'U') IS NULL CREATE TABLE Settings (
            [Key] NVARCHAR(100) PRIMARY KEY,
            [Value] NVARCHAR(500) NOT NULL
        );

        IF OBJECT_ID(N'Users', N'U') IS NULL CREATE TABLE Users (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            Username NVARCHAR(100) NOT NULL UNIQUE,
            PasswordHash NVARCHAR(128) NOT NULL,
            FullName NVARCHAR(200) NOT NULL,
            Role NVARCHAR(50) NOT NULL,
            IsActive INT NOT NULL DEFAULT 1,
            CreatedAt DATETIME2(7) NOT NULL,
            UpdatedAt DATETIME2(7)
        );

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Books_ISBN' AND object_id=OBJECT_ID(N'Books')) CREATE INDEX IX_Books_ISBN ON Books(ISBN);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Books_Category' AND object_id=OBJECT_ID(N'Books')) CREATE INDEX IX_Books_Category ON Books(Category);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Members_Email' AND object_id=OBJECT_ID(N'Members')) CREATE INDEX IX_Members_Email ON Members(Email);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_BookId' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_BookId ON Loans(BookId);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_MemberId' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_MemberId ON Loans(MemberId);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Loans_Status' AND object_id=OBJECT_ID(N'Loans')) CREATE INDEX IX_Loans_Status ON Loans(IsReturned, DueDate);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_Users_Username' AND object_id=OBJECT_ID(N'Users')) CREATE INDEX IX_Users_Username ON Users(Username);
        
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Books_ISBN' AND object_id=OBJECT_ID(N'Books')) CREATE UNIQUE INDEX UX_Books_ISBN ON Books(ISBN) WHERE ISBN IS NOT NULL;
";

    private async Task SeedDefaultDataAsync(SqlConnection connection)
    {
        // Check if books exist
        using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM Settings WHERE [Key] = 'InitialSeedComplete';";
        var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

        if (count > 0) return; // Already seeded

        using var transaction = connection.BeginTransaction();
        try
        {
            // Seed Books
            var books = new[]
            {
                ("Clean Code: A Handbook of Agile Software Craftsmanship", "Robert C. Martin", "978-0132350884", "Computer Science", 2008, 5, 4, "CS-101", "A code of conduct for professional programmers."),
                ("Design Patterns: Elements of Reusable Object-Oriented Software", "Erich Gamma et al.", "978-0201633610", "Computer Science", 1994, 3, 2, "CS-102", "Foundational patterns for software engineering."),
                ("Introduction to Algorithms (CLRS)", "Thomas H. Cormen", "978-0262033848", "Computer Science", 2009, 4, 3, "CS-103", "Comprehensive textbook covering modern algorithmic theory."),
                ("Artificial Intelligence: A Modern Approach", "Stuart Russell, Peter Norvig", "978-0136042594", "Artificial Intelligence", 2020, 4, 3, "AI-201", "The authoritative reference in AI and machine learning."),
                ("Deep Learning", "Ian Goodfellow, Yoshua Bengio", "978-0262035613", "Artificial Intelligence", 2016, 3, 2, "AI-202", "Comprehensive guide to deep neural networks."),
                ("Machine Learning Yearning", "Andrew Ng", "978-0999999991", "Artificial Intelligence", 2018, 5, 5, "AI-203", "Technical strategy for AI projects in the machine learning era."),
                ("The Pragmatic Programmer", "David Thomas, Andrew Hunt", "978-0135957059", "Software Engineering", 2019, 4, 4, "SE-301", "Your journey to mastery in software craft."),
                ("Refactoring: Improving the Design of Existing Code", "Martin Fowler", "978-0134757599", "Software Engineering", 2018, 3, 3, "SE-302", "Principles of code refactoring and clean architecture."),
                ("C# 12 in a Nutshell", "Joseph Albahari", "978-1098147440", "Programming", 2023, 6, 5, "PRG-401", "The definitive desktop reference for C# developers."),
                ("To Kill a Mockingbird", "Harper Lee", "978-0061120084", "Literature", 1960, 4, 3, "LIT-501", "Classic Pulitzer prize-winning novel of warmth and humor."),
                ("1984", "George Orwell", "978-0451524935", "Literature", 1949, 5, 4, "LIT-502", "A startling and haunting dystopian vision."),
                ("A Brief History of Time", "Stephen Hawking", "978-0553380163", "Science", 1988, 4, 4, "SCI-601", "Landmark volume in science writing from the Big Bang to black holes."),
                ("Sapiens: A Brief History of Humankind", "Yuval Noah Harari", "978-0062316097", "History", 2014, 5, 4, "HIS-701", "How an undistinguished ape became the ruler of planet Earth."),
                ("Meditations", "Marcus Aurelius", "978-0140449334", "Philosophy", 2006, 3, 3, "PHI-801", "Timeless personal writings of the Roman Emperor."),
                ("Linear Algebra and Its Applications", "David C. Lay", "978-0321982384", "Mathematics", 2015, 4, 3, "MTH-901", "Fundamental concepts of vectors, matrices, and linear spaces.")
            };

            foreach (var b in books)
            {
                using var insertBook = connection.CreateCommand();
                insertBook.Transaction = transaction;
                insertBook.CommandText = @"
                INSERT INTO Books (Title, Author, ISBN, Category, PublicationYear, TotalCopies, CopiesAvailable, LocationRack, Description, CreatedAt)
                VALUES (@t, @a, @i, @c, @y, @tot, @avail, @loc, @d, @created);";
                insertBook.Parameters.Add("@t", System.Data.SqlDbType.NVarChar, 300).Value = b.Item1;
                insertBook.Parameters.Add("@a", System.Data.SqlDbType.NVarChar, 200).Value = b.Item2;
                insertBook.Parameters.Add("@i", System.Data.SqlDbType.NVarChar, 50).Value = b.Item3;
                insertBook.Parameters.Add("@c", System.Data.SqlDbType.NVarChar, 150).Value = b.Item4;
                insertBook.Parameters.Add("@y", System.Data.SqlDbType.Int).Value = b.Item5;
                insertBook.Parameters.Add("@tot", System.Data.SqlDbType.Int).Value = b.Item6;
                insertBook.Parameters.Add("@avail", System.Data.SqlDbType.Int).Value = b.Item7;
                insertBook.Parameters.Add("@loc", System.Data.SqlDbType.NVarChar, 100).Value = b.Item8;
                insertBook.Parameters.Add("@d", System.Data.SqlDbType.NVarChar, -1).Value = b.Item9;
                insertBook.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
                await insertBook.ExecuteNonQueryAsync();
            }

            // Seed Members
            var members = new[]
            {
                ("Ahmed Hassan", "ahmed.hassan@university.edu", "+201012345678", MembershipType.Student, 3),
                ("Dr. Sarah Mohamed", "s.mohamed@faculty.edu", "+201123456789", MembershipType.Faculty, 10),
                ("Omar Khaled", "omar.khaled@gmail.com", "+201234567890", MembershipType.Regular, 5),
                ("Mariam Youssef", "mariam.y@outlook.com", "+201098765432", MembershipType.Premium, 8),
                ("Mahmoud Ali", "mahmoud.ali@tech.com", "+201155566778", MembershipType.Regular, 5)
            };

            foreach (var m in members)
            {
                using var insertMember = connection.CreateCommand();
                insertMember.Transaction = transaction;
                insertMember.CommandText = @"
                INSERT INTO Members (FullName, Email, PhoneNumber, MembershipType, MembershipDate, MaxBorrowLimit, IsActive, CreatedAt)
                VALUES (@name, @email, @phone, @type, @date, @limit, 1, @created);";
                insertMember.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200).Value = m.Item1;
                insertMember.Parameters.Add("@email", System.Data.SqlDbType.NVarChar, 254).Value = m.Item2;
                insertMember.Parameters.Add("@phone", System.Data.SqlDbType.NVarChar, 50).Value = m.Item3;
                insertMember.Parameters.Add("@type", System.Data.SqlDbType.NVarChar, 50).Value = m.Item4.ToString();
                insertMember.Parameters.Add("@date", System.Data.SqlDbType.Date).Value = DateTime.Today.AddDays(-60);
                insertMember.Parameters.Add("@limit", System.Data.SqlDbType.Int).Value = m.Item5;
                insertMember.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
                await insertMember.ExecuteNonQueryAsync();
            }

            // Seed Loans (Active, Returned, and Overdue)
            var now = DateTime.Today;
            var loans = new[]
            {
                // Active loan (within due date)
                (1, 1, now.AddDays(-5), now.AddDays(9), (DateTime?)null, 0.0m, false, false, "Standard semester loan"),
                // Overdue loan (due 4 days ago)
                (2, 3, now.AddDays(-18), now.AddDays(-4), (DateTime?)null, 2.00m, false, false, "First overdue reminder notice sent"),
                // Active loan
                (4, 2, now.AddDays(-2), now.AddDays(12), (DateTime?)null, 0.0m, false, false, "Research reference loan"),
                // Returned loan (returned on time)
                (10, 4, now.AddDays(-30), now.AddDays(-16), (DateTime?)now.AddDays(-18), 0.0m, true, true, "Returned in pristine condition"),
                // Returned loan with fine paid
                (11, 1, now.AddDays(-40), now.AddDays(-26), (DateTime?)now.AddDays(-20), 3.00m, true, true, "Returned late, fine fully settled")
            };

            foreach (var l in loans)
            {
                using var insertLoan = connection.CreateCommand();
                insertLoan.Transaction = transaction;
                insertLoan.CommandText = @"
                INSERT INTO Loans (BookId, MemberId, BorrowDate, DueDate, ReturnDate, FineAmount, FinePaid, IsReturned, Notes, CreatedAt)
                VALUES (@bid, @mid, @bdate, @ddate, @rdate, @fine, @paid, @ret, @notes, @created);";
                insertLoan.Parameters.Add("@bid", System.Data.SqlDbType.Int).Value = l.Item1;
                insertLoan.Parameters.Add("@mid", System.Data.SqlDbType.Int).Value = l.Item2;
                insertLoan.Parameters.Add("@bdate", System.Data.SqlDbType.Date).Value = l.Item3;
                insertLoan.Parameters.Add("@ddate", System.Data.SqlDbType.Date).Value = l.Item4;
                insertLoan.Parameters.Add("@rdate", System.Data.SqlDbType.Date).Value = l.Item5.HasValue ? (object)l.Item5.Value : (object)DBNull.Value;
                insertLoan.Parameters.Add("@fine", System.Data.SqlDbType.Decimal).Value = l.Item6;
                insertLoan.Parameters.Add("@paid", System.Data.SqlDbType.Int).Value = l.Item7 ? 1 : 0;
                insertLoan.Parameters.Add("@ret", System.Data.SqlDbType.Int).Value = l.Item8 ? 1 : 0;
                insertLoan.Parameters.Add("@notes", System.Data.SqlDbType.NVarChar, -1).Value = l.Item9;
                insertLoan.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
                await insertLoan.ExecuteNonQueryAsync();
            }

            // Seed Default Settings
            var settings = new[]
            {
                ("DefaultDailyFineRate", "0.50"),
                ("GracePeriodDays", "1"),
                ("DefaultBorrowDurationDays", "14"),
                ("ServerPort", "8888")
            };

            foreach (var s in settings)
            {
                using var insertSetting = connection.CreateCommand();
                insertSetting.Transaction = transaction;
                insertSetting.CommandText = "INSERT INTO Settings ([Key], [Value]) VALUES (@k, @v);";
                insertSetting.Parameters.Add("@k", System.Data.SqlDbType.NVarChar, 100).Value = s.Item1;
                insertSetting.Parameters.Add("@v", System.Data.SqlDbType.NVarChar, 500).Value = s.Item2;
                await insertSetting.ExecuteNonQueryAsync();
            }

            using (var marker = connection.CreateCommand())
            {
                marker.Transaction = transaction;
                marker.CommandText = "INSERT INTO Settings ([Key], [Value]) VALUES ('InitialSeedComplete', '1');";
                await marker.ExecuteNonQueryAsync();
            }
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task SeedUsersAsync(SqlConnection connection)
    {
        static string Hash(string plain)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            var b = System.Text.Encoding.UTF8.GetBytes(plain);
            return Convert.ToHexString(sha.ComputeHash(b)).ToLowerInvariant();
        }

        // Ensure 'admin' exists
        using (var checkAdmin = connection.CreateCommand())
        {
            checkAdmin.CommandText = "SELECT COUNT(1) FROM Users WHERE LOWER(Username) = 'admin';";
            if (Convert.ToInt32(await checkAdmin.ExecuteScalarAsync()) == 0)
            {
                using var insertAdmin = connection.CreateCommand();
                insertAdmin.CommandText = @"
                INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive, CreatedAt)
                VALUES ('admin', @p, 'System Administrator', 'Admin', 1, @created);";
                insertAdmin.Parameters.Add("@p", System.Data.SqlDbType.NVarChar, 128).Value = Hash("admin123");
                insertAdmin.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
                await insertAdmin.ExecuteNonQueryAsync();
            }
        }

        // Ensure 'user' exists with password '123456'
        using (var checkUser = connection.CreateCommand())
        {
            checkUser.CommandText = "SELECT COUNT(1) FROM Users WHERE LOWER(Username) = 'user';";
            if (Convert.ToInt32(await checkUser.ExecuteScalarAsync()) == 0)
            {
                using var insertUser = connection.CreateCommand();
                insertUser.CommandText = @"
                INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive, CreatedAt)
                VALUES ('user', @p, 'Library User', 'User', 1, @created);";
                insertUser.Parameters.Add("@p", System.Data.SqlDbType.NVarChar, 128).Value = Hash("123456");
                insertUser.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
                await insertUser.ExecuteNonQueryAsync();
            }
        }
    }
}
