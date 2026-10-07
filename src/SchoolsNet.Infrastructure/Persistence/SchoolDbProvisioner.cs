using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Options;

namespace SchoolsNet.Infrastructure.Persistence;

/// <summary>
/// Creates per-school PostgreSQL databases and applies EF Core school-schema migrations.
/// </summary>
public sealed class SchoolDbProvisioner : ISchoolDbProvisioner
{
    private readonly string _platformConnectionString;
    private readonly ISchoolDbContextFactory _schoolDbContextFactory;
    private readonly ILogger<SchoolDbProvisioner> _logger;

    public SchoolDbProvisioner(
        IOptions<SchoolsNetOptions> options,
        ISchoolDbContextFactory schoolDbContextFactory,
        ILogger<SchoolDbProvisioner> logger)
    {
        _platformConnectionString = options.Value.PlatformConnectionString
            ?? throw new InvalidOperationException("PlatformConnectionString is not configured.");
        _schoolDbContextFactory = schoolDbContextFactory;
        _logger = logger;
    }

    public async Task CreateDatabaseAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        ValidateDatabaseName(databaseName);

        await using var connection = new NpgsqlConnection(_platformConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using (var existsCmd = new NpgsqlCommand(
                           "SELECT 1 FROM pg_database WHERE datname = @name",
                           connection))
        {
            existsCmd.Parameters.AddWithValue("name", databaseName);
            var exists = await existsCmd.ExecuteScalarAsync(cancellationToken);
            if (exists is not null)
            {
                _logger.LogInformation("School database {DatabaseName} already exists.", databaseName);
                return;
            }
        }

        // Database names cannot be parameterised; value is validated above.
        await using var createCmd = new NpgsqlCommand(
            $"CREATE DATABASE \"{databaseName}\" ENCODING 'UTF8'",
            connection);
        await createCmd.ExecuteNonQueryAsync(cancellationToken);
        _logger.LogInformation("Created school database {DatabaseName}.", databaseName);
    }

    public async Task MigrateSchoolSchemaAsync(string databaseName, CancellationToken cancellationToken = default)
    {
        ValidateDatabaseName(databaseName);

        await using var db = _schoolDbContextFactory.Create(databaseName);
        await SchemaMigrator.ApplyAsync(db, legacyTableName: "users", _logger, cancellationToken);
        _logger.LogInformation("Applied school schema migrations for {DatabaseName}.", databaseName);
    }

    private static void ValidateDatabaseName(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.", nameof(databaseName));
        }

        if (databaseName.Length is < 3 or > 63)
        {
            throw new ArgumentException("Database name must be between 3 and 63 characters.", nameof(databaseName));
        }

        if (!databaseName.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            throw new ArgumentException(
                "Database name may only contain letters, digits, and underscores.",
                nameof(databaseName));
        }
    }
}
