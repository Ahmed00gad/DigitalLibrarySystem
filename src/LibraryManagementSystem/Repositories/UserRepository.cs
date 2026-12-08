using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.Data.SqlClient;

namespace LibraryManagementSystem.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DatabaseContext _context;

    public UserRepository(DatabaseContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapUser(reader);
        }
        return null;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users WHERE LOWER(Username) = LOWER(@u);";
        cmd.Parameters.Add("@u", System.Data.SqlDbType.NVarChar, 100).Value = username.Trim();

        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return MapUser(reader);
        }
        return null;
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE LOWER(Username) = LOWER(@u);";
        cmd.Parameters.Add("@u", System.Data.SqlDbType.NVarChar, 100).Value = username.Trim();

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }

    public async Task<IReadOnlyList<User>> GetAllAsync()
    {
        var list = new List<User>();
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Users ORDER BY Username ASC;";

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(MapUser(reader));
        }
        return list;
    }

    public async Task<int> AddAsync(User user)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Users (Username, PasswordHash, FullName, Role, IsActive, CreatedAt, UpdatedAt)
            VALUES (@u, @p, @name, @role, @active, @created, @updated);
            SELECT CAST(SCOPE_IDENTITY() AS int);";

        cmd.Parameters.Add("@u", System.Data.SqlDbType.NVarChar, 100).Value = user.Username.Trim();
        cmd.Parameters.Add("@p", System.Data.SqlDbType.NVarChar, 128).Value = user.PasswordHash;
        cmd.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200).Value = user.FullName.Trim();
        cmd.Parameters.Add("@role", System.Data.SqlDbType.NVarChar, 50).Value = user.Role;
        cmd.Parameters.Add("@active", System.Data.SqlDbType.Int).Value = user.IsActive ? 1 : 0;
        cmd.Parameters.Add("@created", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DBNull.Value;

        var id = await cmd.ExecuteScalarAsync();
        user.Id = Convert.ToInt32(id);
        return user.Id;
    }

    public async Task<bool> UpdateAsync(User user)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE Users
            SET Username = @u,
                PasswordHash = @p,
                FullName = @name,
                Role = @role,
                IsActive = @active,
                UpdatedAt = @updated
            WHERE Id = @id;";

        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = user.Id;
        cmd.Parameters.Add("@u", System.Data.SqlDbType.NVarChar, 100).Value = user.Username.Trim();
        cmd.Parameters.Add("@p", System.Data.SqlDbType.NVarChar, 128).Value = user.PasswordHash;
        cmd.Parameters.Add("@name", System.Data.SqlDbType.NVarChar, 200).Value = user.FullName.Trim();
        cmd.Parameters.Add("@role", System.Data.SqlDbType.NVarChar, 50).Value = user.Role;
        cmd.Parameters.Add("@active", System.Data.SqlDbType.Int).Value = user.IsActive ? 1 : 0;
        cmd.Parameters.Add("@updated", System.Data.SqlDbType.DateTime2).Value = DateTime.UtcNow;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = await _context.OpenConnectionAsync();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Users WHERE Id = @id;";
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

        var rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0;
    }

    private static User MapUser(SqlDataReader reader)
    {
        return new User
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Username = reader.GetString(reader.GetOrdinal("Username")),
            PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
            FullName = reader.GetString(reader.GetOrdinal("FullName")),
            Role = reader.GetString(reader.GetOrdinal("Role")),
            IsActive = reader.GetInt32(reader.GetOrdinal("IsActive")) == 1,
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt"))
        };
    }
}
