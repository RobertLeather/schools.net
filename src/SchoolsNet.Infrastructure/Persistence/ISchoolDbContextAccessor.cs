namespace SchoolsNet.Infrastructure.Persistence;

public interface ISchoolDbContextAccessor
{
    SchoolDbContext DbContext { get; }
}
