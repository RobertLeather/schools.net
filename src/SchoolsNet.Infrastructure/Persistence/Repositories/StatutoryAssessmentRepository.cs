using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class StatutoryAssessmentRepository : IStatutoryAssessmentRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public StatutoryAssessmentRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<StatutoryAssessmentResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.StatutoryAssessments.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<StatutoryAssessmentResult?> GetByKeyAsync(
        Guid pupilId,
        string assessmentType,
        string subject,
        string academicYear,
        CancellationToken cancellationToken = default)
    {
        var type = assessmentType.Trim().ToLowerInvariant();
        var year = academicYear.Trim();
        var subj = subject.Trim();
        return Db.StatutoryAssessments.FirstOrDefaultAsync(
            r => r.PupilId == pupilId
                 && r.AssessmentType == type
                 && r.Subject == subj
                 && r.AcademicYear == year,
            cancellationToken);
    }

    public async Task<IReadOnlyList<StatutoryAssessmentResult>> ListAsync(
        Guid? pupilId,
        string? assessmentType,
        string? academicYear,
        CancellationToken cancellationToken = default)
    {
        var query = Db.StatutoryAssessments.AsQueryable();
        if (pupilId is not null)
        {
            query = query.Where(r => r.PupilId == pupilId);
        }

        if (!string.IsNullOrWhiteSpace(assessmentType))
        {
            var type = assessmentType.Trim().ToLowerInvariant();
            query = query.Where(r => r.AssessmentType == type);
        }

        if (!string.IsNullOrWhiteSpace(academicYear))
        {
            var year = academicYear.Trim();
            query = query.Where(r => r.AcademicYear == year);
        }

        return await query
            .OrderByDescending(r => r.ResultDate)
            .ThenBy(r => r.Subject)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StatutoryAssessmentResult>> ListByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        var set = ids.ToHashSet();
        if (set.Count == 0)
        {
            return [];
        }

        return await Db.StatutoryAssessments.Where(r => set.Contains(r.Id)).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default)
    {
        Db.StatutoryAssessments.Add(result);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(StatutoryAssessmentResult result, CancellationToken cancellationToken = default)
    {
        Db.StatutoryAssessments.Update(result);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
