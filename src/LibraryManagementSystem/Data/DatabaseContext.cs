using Microsoft.Data.SqlClient;
using System.Data;
namespace LibraryManagementSystem.Data;
public class DatabaseContext
{
    private readonly string _connectionString;
    private readonly string _databaseName;
    public DatabaseContext(string dbPath = "library.db")
    {
        _databaseName = dbPath == "library.db" ? "DigitalLibrarySystem" : "DLS_" + Path.GetFileNameWithoutExtension(dbPath);
        if (!_databaseName.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') || _databaseName.Length > 128)
            throw new ArgumentException("Invalid database name.");
        var builder = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("DLS_SQL_CONNECTION") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True;");
        builder.InitialCatalog = _databaseName;
        _connectionString = builder.ConnectionString;
    }
    public SqlConnection CreateConnection() => new(_connectionString);
    private SqlConnection MasterConnection()
    {
        var builder = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
        return new SqlConnection(builder.ConnectionString);
    }
    public async Task EnsureDatabaseAsync()
    {
        using var connection = MasterConnection();
        await connection.OpenAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"IF DB_ID(@name) IS NULL CREATE DATABASE [{_databaseName}];";
        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = _databaseName;
        await cmd.ExecuteNonQueryAsync();
    }
    public async Task<SqlConnection> OpenConnectionAsync()
    {
        var connection = CreateConnection();
        try { await connection.OpenAsync(); return connection; }
        catch { connection.Dispose(); throw; }
    }
    public void DropTestDatabase()
    {
        if (!_databaseName.StartsWith("DLS_test_", StringComparison.Ordinal)) throw new InvalidOperationException("Only test databases may be removed.");
        SqlConnection.ClearAllPools();
        using var connection = MasterConnection(); connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = $"IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]; END";
        cmd.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = _databaseName;
        cmd.ExecuteNonQuery();
    }
}
