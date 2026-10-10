using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ProgressRecordRepository : IProgressRecordRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ProgressRecordRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<ProgressRecord?> GetByKeyAsync(
        Guid pupilId,
        string subject,
        string academicYear,
        string checkpoint,
        CancellationToken cancellationToken = default)
    {
        var subjectKey = ProgressSubjects.Normalise(subject);
        var point = ProgressCheckpoints.Normalise(checkpoint);
        var year = academicYear.Trim();
        return Db.ProgressRecords.FirstOrDefaultAsync(
            r => r.PupilId == pupilId
                 && r.Subject == subjectKey
                 && r.AcademicYear == year
                 && r.Checkpoint == point,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ProgressRecord>> ListAsync(
        string academicYear,
        string? checkpoint,
        IReadOnlyCollection<Guid>? pupilIds,
        CancellationToken cancellationToken = default)
    {
        var year = academicYear.Trim();
        var query = Db.ProgressRecords.Where(r => r.AcademicYear == year);
        if (!string.IsNullOrWhiteSpace(checkpoint))
        {
            var point = ProgressCheckpoints.Normalise(checkpoint);
            query = query.Where(r => r.Checkpoint == point);
        }

        if (pupilIds is { Count: > 0 })
        {
            query = query.Where(r => pupilIds.Contains(r.PupilId));
        }

        return await query
            .OrderBy(r => r.Subject)
            .ThenBy(r => r.Checkpoint)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ProgressRecord record, CancellationToken cancellationToken = default)
    {
        Db.ProgressRecords.Add(record);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(ProgressRecord record, CancellationToken cancellationToken = default)
    {
        Db.ProgressRecords.Update(record);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
