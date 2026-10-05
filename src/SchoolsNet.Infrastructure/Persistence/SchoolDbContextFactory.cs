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
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new ArgumentException("Database name is required.", nameof(databaseName));
        }

        var builder = new NpgsqlConnectionStringBuilder(_platformConnectionString)
        {
            Database = databaseName.Trim().ToLowerInvariant()
        };

        var options = new DbContextOptionsBuilder<SchoolDbContext>()
            .UseNpgsql(builder.ConnectionString)
            .Options;

        return new SchoolDbContext(options);
    }
}
