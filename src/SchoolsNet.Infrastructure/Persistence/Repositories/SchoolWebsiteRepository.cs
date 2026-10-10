using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SchoolWebsiteRepository : ISchoolWebsiteRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SchoolWebsiteRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<SchoolWebsite?> GetAsync(CancellationToken cancellationToken = default) =>
        Db.SchoolWebsites
            .Include(site => site.Pages)
            .Include(site => site.Links)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task AddAsync(SchoolWebsite website, CancellationToken cancellationToken = default)
    {
        Db.SchoolWebsites.Add(website);
        await Db.SaveChangesAsync(cancellationToken);
        website.ClearDomainEvents();
    }

    public async Task UpdateAsync(SchoolWebsite website, CancellationToken cancellationToken = default)
    {
        if (Db.Entry(website).State == EntityState.Detached)
        {
            Db.SchoolWebsites.Update(website);
        }

        await Db.SaveChangesAsync(cancellationToken);
        website.ClearDomainEvents();
    }
}
