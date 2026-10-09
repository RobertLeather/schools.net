using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Tracker;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Infrastructure.Reporting;

/// <summary>ROLE-04: MAT Tracker counts only — no pupil names.</summary>
public sealed class MatTrackerSnapshotReader : IMatTrackerSnapshotReader
{
    private readonly ITenantRepository _tenants;
    private readonly ISchoolDbContextFactory _schoolFactory;

    public MatTrackerSnapshotReader(ITenantRepository tenants, ISchoolDbContextFactory schoolFactory)
    {
        _tenants = tenants;
        _schoolFactory = schoolFactory;
    }

    public async Task<IReadOnlyList<SchoolTrackerSnapshot>> ReadAsync(
        Guid matId,
        string academicYear,
        string term,
        CancellationToken cancellationToken = default)
    {
        if (matId == Guid.Empty)
        {
            throw new ArgumentException("MAT id is required.", nameof(matId));
        }

        var year = string.IsNullOrWhiteSpace(academicYear)
            ? TrackerCalendar.CurrentAcademicYear(DateTimeOffset.UtcNow)
            : academicYear.Trim();
        var requestedTerm = string.IsNullOrWhiteSpace(term)
            ? TrackerCalendar.CurrentTerm(DateTimeOffset.UtcNow)
            : TrackerTerms.Normalise(term);

        var tenants = await _tenants.ListByMatIdAsync(matId, cancellationToken);
        var snapshots = new List<SchoolTrackerSnapshot>();
        foreach (var tenant in tenants)
        {
            if (tenant.Status != TenantStatus.Active)
            {
                continue;
            }

            await using var db = _schoolFactory.Create(tenant.DatabaseName);
            snapshots.Add(await ReadSchoolAsync(db, tenant, year, requestedTerm, cancellationToken));
        }

        return snapshots;
    }

    private static async Task<SchoolTrackerSnapshot> ReadSchoolAsync(
        SchoolDbContext db,
        Tenant tenant,
        string academicYear,
        string term,
        CancellationToken cancellationToken)
    {
        var pupils = await db.Pupils.Where(p => p.DeletedAt == null).ToListAsync(cancellationToken);
        var judgements = await db.TrackerJudgements
            .Where(j => j.AcademicYear == academicYear)
            .ToListAsync(cancellationToken);
        var statutory = await db.StatutoryAssessments
            .Where(r => r.AcademicYear == academicYear)
            .ToListAsync(cancellationToken);
        var grid = TrackerGridBuilder.Build(null, pupils, judgements, statutory, academicYear, term);
        return new SchoolTrackerSnapshot(
            tenant.Id,
            tenant.Slug.Value,
            tenant.Name,
            grid.Rows.Count,
            grid.GapPupilCount,
            judgements.Count);
    }
}
