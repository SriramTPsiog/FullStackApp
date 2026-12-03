using System.Data;
using Microsoft.Data.SqlClient;

namespace SchoolResources.AdoNet.Api.Data;

public class SqlUserRepository(IConfiguration configuration)
{
    private readonly string _connectionString =
        configuration.GetConnectionString("SchoolResources")
        ?? throw new InvalidOperationException("Missing SchoolResources connection string.");

    public async Task<bool> RegisterAsync(
        string name, DateOnly dateOfBirth, string email,
        string passwordHash, string role, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.Users (Name, DateOfBirth, Email, PasswordHash, [Role])
            VALUES (@Name, @DateOfBirth, @Email, @PasswordHash, @Role);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = name;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value =
            dateOfBirth.ToDateTime(TimeOnly.MinValue);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 512).Value = passwordHash;
        command.Parameters.Add("@Role", SqlDbType.NVarChar, 10).Value = role;

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }
    public async Task<(int Id, string PasswordHash, string Role)?> FindByEmailAsync(
    string email, CancellationToken cancellationToken)
    {
        const string sql = """
        SELECT Id, PasswordHash, [Role]
        FROM dbo.Users
        WHERE Email = @Email;
        """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return (reader.GetInt32(0), reader.GetString(1), reader.GetString(2));
    }
}