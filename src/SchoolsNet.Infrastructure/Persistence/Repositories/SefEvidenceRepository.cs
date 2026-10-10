using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Analytics;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SefEvidenceRepository : ISefEvidenceRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SefEvidenceRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<IReadOnlyList<SefEvidence>> ListAsync(
        string academicYear,
        CancellationToken cancellationToken = default)
    {
        var year = academicYear.Trim();
        return await Db.SefEvidenceNotes
            .Where(e => e.AcademicYear == year)
            .OrderByDescending(e => e.RecordedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(SefEvidence evidence, CancellationToken cancellationToken = default)
    {
        Db.SefEvidenceNotes.Add(evidence);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
