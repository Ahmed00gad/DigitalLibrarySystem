# Digital Library System — CS312 ADO.NET

Windows Forms / C# / .NET 10 / SQL Server Express LocalDB / Microsoft.Data.SqlClient.

## Setup on Windows
1. Install Visual Studio with .NET desktop development, .NET 10 SDK and SQL Server Express LocalDB (Individual components).
2. Open `DigitalLibrarySystem.sln`, restore NuGet packages, set LibraryManagementSystem as startup project, build and run.
3. Default server: `(localdb)\MSSQLLocalDB`, Windows integrated authentication. The app creates `DigitalLibrarySystem`, its tables and sample data on first launch. `Database.sql` is also provided for manual schema setup (run in SSMS with GO batch support). Do not manually add rows before first launch.
4. Demo login: admin / admin123; regular user: user / 123456. Demo accounts only.
5. Optional: set environment variable `DLS_SQL_CONNECTION` to a SQL Server connection string with create-database rights; the application sets the database name itself.

The old SQLite file is not imported; a fresh SQL Server database is used. Data persists across launches. No existing SQLite database is deleted.

## ADO.NET coverage
- DatabaseContext: SqlConnection, connection string, safe disposal.
- DatabaseInitializer and Database.sql: relational tables, identity PKs, FKs, sample records.
- Repositories: parameterized SqlCommand, ExecuteReader, ExecuteScalar, ExecuteNonQuery, typed parameters and null handling.
- MainForm RefreshBooksListAsync: SqlDataAdapter.Fill, DataTable and DataGridView binding, search and filtering.
- CirculationService / LoanRepository: explicit BeginTransaction, Commit, Rollback for borrowing and returning.
- Existing GUI: CRUD, record selection, validation, refresh, reports and charts.
- Program and services: SQL exception handling.

## Test before submitting
Build Solution, then Test > Run All Tests. Test projects create isolated LocalDB databases and remove them after each test. Manually verify login, add/edit/delete a new book and member, search/filter, borrow/return, dashboard counts, restart persistence. The circulation tests include successful borrow and an invalid-member rollback case. Check GitHub contains all source files and Database.sql. This conversion has not been compiled or run in Windows yet.

## Phase 3 integration
See `PHASE3_GUIDE_AR.md` for the integrated Network & Background Tasks tab, two-client demonstration, audit progress/cancellation, test checklist, and viva questions. The new persistent TCP client runs inside the original Windows Forms project. The server binds to loopback for local classroom use. Build and test on Windows before submission; this archive is source code, not a verified executable.
