using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace SchoolsNet.Infrastructure.Persistence;

/// <summary>
/// Applies EF Core migrations. Databases previously created with EnsureCreated are
/// baselined so production upgrades can continue from the current model.
/// </summary>
public static class SchemaMigrator
{
    public static async Task ApplyAsync(
        DbContext db,
        string legacyTableName,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var history = db.GetService<IHistoryRepository>();
        var connection = db.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            if (!await history.ExistsAsync(cancellationToken)
                && await TableExistsAsync(connection, legacyTableName, cancellationToken))
            {
                logger.LogWarning(
                    "Baselining EF migrations for a schema created without a history table (legacy table {Table}).",
                    legacyTableName);

                await history.CreateAsync(cancellationToken);
                foreach (var migrationId in db.Database.GetMigrations())
                {
                    var insert = history.GetInsertScript(new HistoryRow(migrationId, ProductVersion));
                    await db.Database.ExecuteSqlRawAsync(insert, cancellationToken);
                }
            }
        }
        finally
        {
            if (openedHere)
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        await db.Database.MigrateAsync(cancellationToken);
    }

    private static string ProductVersion =>
        typeof(HistoryRow).Assembly.GetName().Version?.ToString(3) ?? "10.0.0";

    private static async Task<bool> TableExistsAsync(
        DbConnection connection,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT 1
            FROM information_schema.tables
            WHERE table_schema = 'public' AND table_name = @name
            LIMIT 1
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "name";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result is not DBNull;
    }
}
