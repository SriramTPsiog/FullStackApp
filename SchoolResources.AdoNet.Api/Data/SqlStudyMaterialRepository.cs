using Microsoft.Data.SqlClient;
using SchoolResources.AdoNet.Api.Models;
using System.Data;

namespace SchoolResources.AdoNet.Api.Data;

public class SqlStudyMaterialRepository(IConfiguration configuration)
    : IStudyMaterialRepository
{
    private readonly string _connectionString =
    configuration.GetConnectionString("SchoolResources")
    ?? throw new InvalidOperationException("Missing SchoolResources connection string.");

    public async Task<IReadOnlyList<StudyMaterial>> GetAllAsync(
        CancellationToken cancellationToken)
    {

        var connectionString = configuration.GetConnectionString("SchoolResources")
            ?? throw new InvalidOperationException("Missing SchoolResources connection string.");

        const string sql = """
            SELECT Id, Title, Subject, Description
            FROM dbo.StudyMaterials
            ORDER BY Id;
            """;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var materials = new List<StudyMaterial>();

        while (await reader.ReadAsync(cancellationToken))
        {
            materials.Add(new StudyMaterial(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3)));
        }

        return materials;
    }
    public async Task<StudyMaterial> CreateAsync(
    StudyMaterialInput input, CancellationToken cancellationToken)
    {
        const string sql = """
        INSERT INTO dbo.StudyMaterials (Title, Subject, Description)
        OUTPUT INSERTED.Id
        VALUES (@Title, @Subject, @Description);
        """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 150).Value = input.Title;
        command.Parameters.Add("@Subject", SqlDbType.NVarChar, 100).Value = input.Subject;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = input.Description;

        if (await command.ExecuteScalarAsync(cancellationToken) is not int id)
            throw new InvalidOperationException("SQL Server did not return the new material ID.");

        return new StudyMaterial(id, input.Title, input.Subject, input.Description);
    }
    public async Task<bool> UpdateAsync(
    int id, StudyMaterialInput input, CancellationToken cancellationToken)
    {
        const string sql = """
        UPDATE dbo.StudyMaterials
        SET Title = @Title, Subject = @Subject, Description = @Description
        OUTPUT INSERTED.Id
        WHERE Id = @Id;
        """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 150).Value = input.Title;
        command.Parameters.Add("@Subject", SqlDbType.NVarChar, 100).Value = input.Subject;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = input.Description;

        return await command.ExecuteScalarAsync(cancellationToken) is int;
    }
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        const string sql = """
        DELETE FROM dbo.StudyMaterials
        OUTPUT DELETED.Id
        WHERE Id = @Id;
        """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        return await command.ExecuteScalarAsync(cancellationToken) is int;
    }
}