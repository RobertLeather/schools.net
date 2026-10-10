using SchoolsNet.Domain.Website;

namespace SchoolsNet.Domain.Ports;

public interface ISchoolWebsiteRepository
{
    Task<SchoolWebsite?> GetAsync(CancellationToken cancellationToken = default);

    Task AddAsync(SchoolWebsite website, CancellationToken cancellationToken = default);

    Task UpdateAsync(SchoolWebsite website, CancellationToken cancellationToken = default);
}
