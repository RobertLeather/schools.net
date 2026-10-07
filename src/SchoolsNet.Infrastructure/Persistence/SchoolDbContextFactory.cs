using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using SchoolsNet.Infrastructure.Options;

namespace SchoolsNet.Infrastructure.Persistence;

public sealed class SchoolDbContextFactory : ISchoolDbContextFactory
{
    private readonly string _platformConnectionString;

    public SchoolDbContextFactory(IOptions<SchoolsNetOptions> options)
    {
        _platformConnectionString = options.Value.PlatformConnectionString
            ?? throw new InvalidOperationException("PlatformConnectionString is not configured.");
    }

    public SchoolDbContext Create(string databaseName)
    {
        var normalised = NormaliseDatabaseName(databaseName);

        var builder = new NpgsqlConnectionStringBuilder(_platformConnectionString)
        {
            Database = normalised
        };

        var options = new DbContextOptionsBuilder<SchoolDbContext>()
            .UseNpgsql(builder.ConnectionString, npgsql => npgsql.MigrationsAssembly(typeof(SchoolDbContext).Assembly.GetName().Name))
            .Options;

        return new SchoolDbContext(options);
    }

    /// <summary>
    /// SEC-01: school connections are opened only with a catalog database name.
    /// Client-supplied connection fragments (spaces, semicolons) are rejected.
    /// </summary>
    public static string NormaliseDatabaseName(string databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.", nameof(databaseName));
        }

        var normalised = databaseName.Trim().ToLowerInvariant();
        if (normalised.Length is < 3 or > 63)
        {
            throw new ArgumentException("Database name must be between 3 and 63 characters.", nameof(databaseName));
        }

        if (!normalised.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            throw new ArgumentException(
                "Database name may only contain letters, digits, and underscores.",
                nameof(databaseName));
        }

        return normalised;
    }
}
