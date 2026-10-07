using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class PupilRepository : IPupilRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public PupilRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Pupils.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default)
    {
        var normalised = upn.Trim();
        return Db.Pupils.FirstOrDefaultAsync(p => p.Upn == normalised, cancellationToken);
    }

    public async Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.Pupils.OrderBy(p => p.Name.FamilyName).ThenBy(p => p.Name.GivenName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Pupil>> ListByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return [];
        }

        return await Db.Pupils.Where(p => idList.Contains(p.Id)).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Pupil pupil, CancellationToken cancellationToken = default)
    {
        Db.Pupils.Add(pupil);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Pupil pupil, CancellationToken cancellationToken = default)
    {
        Db.Pupils.Update(pupil);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddContactLinkAsync(PupilContactLink link, CancellationToken cancellationToken = default)
    {
        Db.PupilContactLinks.Add(link);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PupilContactLink>> GetContactLinksAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default) =>
        await Db.PupilContactLinks
            .Where(l => l.PupilId == pupilId)
            .OrderBy(l => l.Priority)
            .ToListAsync(cancellationToken);
}
