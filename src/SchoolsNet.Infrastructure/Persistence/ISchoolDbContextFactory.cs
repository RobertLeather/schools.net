namespace SchoolsNet.Infrastructure.Persistence;

public interface ISchoolDbContextFactory
{
    SchoolDbContext Create(string databaseName);
}
