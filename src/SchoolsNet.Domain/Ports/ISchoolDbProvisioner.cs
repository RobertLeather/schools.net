namespace SchoolsNet.Domain.Ports;

public interface ISchoolDbProvisioner
{
    Task CreateDatabaseAsync(string databaseName, CancellationToken cancellationToken = default);

    Task MigrateSchoolSchemaAsync(string databaseName, CancellationToken cancellationToken = default);
}
