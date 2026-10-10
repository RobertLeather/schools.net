using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Exams;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class ExamEntryRepository : IExamEntryRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public ExamEntryRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<ExamEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.ExamEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<ExamEntry?> GetByKeyAsync(
        Guid pupilId,
        string qualification,
        string subject,
        string series,
        CancellationToken cancellationToken = default)
    {
        var qualificationKey = ExamQualifications.Normalise(qualification);
        var subjectKey = ProgressSubjects.Normalise(subject);
        var seriesKey = ExamSeries.Normalise(series);
        return Db.ExamEntries.FirstOrDefaultAsync(
            e => e.PupilId == pupilId
                 && e.Qualification == qualificationKey
                 && e.Subject == subjectKey
                 && e.Series == seriesKey,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ExamEntry>> ListAsync(string? series, CancellationToken cancellationToken = default)
    {
        var query = Db.ExamEntries.AsQueryable();
        if (!string.IsNullOrWhiteSpace(series))
        {
            var seriesKey = ExamSeries.Normalise(series);
            query = query.Where(e => e.Series == seriesKey);
        }

        return await query
            .OrderBy(e => e.Series)
            .ThenBy(e => e.Subject)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ExamEntry entry, CancellationToken cancellationToken = default)
    {
        Db.ExamEntries.Add(entry);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(ExamEntry entry, CancellationToken cancellationToken = default)
    {
        Db.ExamEntries.Update(entry);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
