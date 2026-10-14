using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class PupilRepository : IPupilRepository
{
    private readonly ISchoolDbContextAccessor _accessor;
    private readonly PlatformDbContext _platform;

    public PupilRepository(ISchoolDbContextAccessor accessor, PlatformDbContext platform)
    {
        _accessor = accessor;
        _platform = platform;
    }

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<Pupil?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var pupil = await Db.Pupils.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        await HydrateYearNamesAsync(pupil is null ? [] : [pupil], cancellationToken);
        return pupil;
    }

    public async Task<Pupil?> GetByUpnAsync(string upn, CancellationToken cancellationToken = default)
    {
        var normalised = upn.Trim();
        var pupil = await Db.Pupils.FirstOrDefaultAsync(p => p.Upn == normalised, cancellationToken);
        await HydrateYearNamesAsync(pupil is null ? [] : [pupil], cancellationToken);
        return pupil;
    }

    public async Task<IReadOnlyList<Pupil>> ListAsync(CancellationToken cancellationToken = default)
    {
        var pupils = await Db.Pupils
            .OrderBy(p => p.Name.FamilyName)
            .ThenBy(p => p.Name.GivenName)
            .ToListAsync(cancellationToken);
        await HydrateYearNamesAsync(pupils, cancellationToken);
        return pupils;
    }

    public async Task<IReadOnlyList<Pupil>> ListByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return [];
        }

        var pupils = await Db.Pupils.Where(p => idList.Contains(p.Id)).ToListAsync(cancellationToken);
        await HydrateYearNamesAsync(pupils, cancellationToken);
        return pupils;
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

    private async Task HydrateYearNamesAsync(IReadOnlyList<Pupil> pupils, CancellationToken cancellationToken)
    {
        var yearIds = pupils
            .Select(pupil => pupil.YearId)
            .Where(yearId => yearId.HasValue)
            .Select(yearId => yearId!.Value)
            .Distinct()
            .ToList();
        if (yearIds.Count == 0)
        {
            return;
        }

        var names = await _platform.SchoolYears
            .AsNoTracking()
            .Where(year => yearIds.Contains(year.Id))
            .Select(year => new { year.Id, year.Name })
            .ToListAsync(cancellationToken);
        var lookup = names.ToDictionary(year => year.Id, year => year.Name);
        foreach (var pupil in pupils)
        {
            pupil.ApplyYearName(
                pupil.YearId is Guid id && lookup.TryGetValue(id, out var name) ? name : null);
        }
    }
}
