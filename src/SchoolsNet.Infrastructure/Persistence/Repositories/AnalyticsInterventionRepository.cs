using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class AnalyticsInterventionRepository : IAnalyticsInterventionRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public AnalyticsInterventionRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<AnalyticsIntervention?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.AnalyticsInterventions.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<AnalyticsIntervention?> FindOpenAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        CancellationToken cancellationToken = default)
    {
        var subjectKey = ProgressSubjects.Normalise(subject);
        var year = academicYear.Trim();
        return Db.AnalyticsInterventions.FirstOrDefaultAsync(
            i => i.PupilId == pupilId
                 && i.Subject == subjectKey
                 && i.AcademicYear == year
                 && i.Status == InterventionStatuses.Open,
            cancellationToken);
    }

    public async Task<IReadOnlyList<AnalyticsIntervention>> ListAsync(
        string academicYear,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var year = academicYear.Trim();
        var query = Db.AnalyticsInterventions.Where(i => i.AcademicYear == year);
        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(i => i.Status == status.Trim().ToLowerInvariant());
        }

        return await query
            .OrderByDescending(i => i.OpenedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default)
    {
        Db.AnalyticsInterventions.Add(intervention);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AnalyticsIntervention intervention, CancellationToken cancellationToken = default)
    {
        Db.AnalyticsInterventions.Update(intervention);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
