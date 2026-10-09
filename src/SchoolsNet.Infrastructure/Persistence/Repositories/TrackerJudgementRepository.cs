using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class TrackerJudgementRepository : ITrackerJudgementRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public TrackerJudgementRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<TrackerJudgement?> GetByKeyAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        string term,
        CancellationToken cancellationToken = default)
    {
        var subjectKey = TrackerSubjects.Normalise(subject);
        var termKey = TrackerTerms.Normalise(term);
        var year = academicYear.Trim();
        return Db.TrackerJudgements.FirstOrDefaultAsync(
            j => j.PupilId == pupilId
                 && j.Subject == subjectKey
                 && j.AcademicYear == year
                 && j.Term == termKey,
            cancellationToken);
    }

    public async Task<IReadOnlyList<TrackerJudgement>> ListAsync(
        string academicYear,
        string? term,
        IReadOnlyCollection<Guid>? pupilIds,
        CancellationToken cancellationToken = default)
    {
        var year = academicYear.Trim();
        var query = Db.TrackerJudgements.Where(j => j.AcademicYear == year);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var termKey = TrackerTerms.Normalise(term);
            query = query.Where(j => j.Term == termKey);
        }

        if (pupilIds is { Count: > 0 })
        {
            query = query.Where(j => pupilIds.Contains(j.PupilId));
        }

        return await query
            .OrderBy(j => j.Subject)
            .ThenBy(j => j.Term)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default)
    {
        Db.TrackerJudgements.Add(judgement);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TrackerJudgement judgement, CancellationToken cancellationToken = default)
    {
        Db.TrackerJudgements.Update(judgement);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
