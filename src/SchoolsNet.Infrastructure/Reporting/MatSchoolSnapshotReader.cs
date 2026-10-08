using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;
using SchoolsNet.Domain.Statutory;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Persistence;

namespace SchoolsNet.Infrastructure.Reporting;

/// <summary>
/// RPT-04: explicit authorised MAT aggregate path. Opens each school database named
/// in the platform catalog for the current MAT. Returns counts and rates only.
/// </summary>
public sealed class MatSchoolSnapshotReader : IMatSchoolSnapshotReader
{
    private readonly ITenantRepository _tenants;
    private readonly ISchoolDbContextFactory _schoolFactory;

    public MatSchoolSnapshotReader(ITenantRepository tenants, ISchoolDbContextFactory schoolFactory)
    {
        _tenants = tenants;
        _schoolFactory = schoolFactory;
    }

    public async Task<IReadOnlyList<SchoolAggregateSnapshot>> ReadAsync(
        Guid matId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (matId == Guid.Empty)
        {
            throw new ArgumentException("MAT id is required.", nameof(matId));
        }

        var tenants = await _tenants.ListByMatIdAsync(matId, cancellationToken);
        var snapshots = new List<SchoolAggregateSnapshot>();
        foreach (var tenant in tenants)
        {
            if (tenant.Status != TenantStatus.Active)
            {
                continue;
            }

            await using var db = _schoolFactory.Create(tenant.DatabaseName);
            snapshots.Add(await ReadSchoolAsync(db, tenant, from, to, cancellationToken));
        }

        return snapshots;
    }

    private static async Task<SchoolAggregateSnapshot> ReadSchoolAsync(
        SchoolDbContext db,
        Tenant tenant,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var pupils = await db.Pupils.ToListAsync(cancellationToken);
        var groups = await db.TeachingGroups.ToListAsync(cancellationToken);
        var codes = (await db.AttendanceCodes.ToListAsync(cancellationToken))
            .ToDictionary(c => c.Code, StringComparer.Ordinal);
        var registers = await db.AttendanceRegisters
            .Where(r => r.SessionDate >= from && r.SessionDate <= to)
            .ToListAsync(cancellationToken);
        if (registers.Count > 0)
        {
            var registerIds = registers.Select(r => r.Id).ToList();
            var marks = await db.AttendanceMarks
                .Where(m => registerIds.Contains(m.RegisterId))
                .ToListAsync(cancellationToken);
            var byRegister = marks.GroupBy(m => m.RegisterId).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var register in registers)
            {
                register.HydrateMarks(byRegister.GetValueOrDefault(register.Id) ?? []);
            }
        }

        var fromDt = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toDt = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var incidents = await db.BehaviourIncidents
            .Where(i => i.OccurredAt >= fromDt && i.OccurredAt <= toDt)
            .ToListAsync(cancellationToken);
        var openIncidents = incidents.Count(i => i.Status == IncidentStatuses.Open);

        var eligibility = await db.MealEligibilities.ToListAsync(cancellationToken);
        var fsm = eligibility.Count(e => e.IsActiveOn(to) && MealEligibilityStatuses.CountsAsFree(e.Status));

        var census = await db.CensusReturns.ToListAsync(cancellationToken);
        var outstanding = census.Count(r => r.Status != CensusReturnStatuses.Submitted);

        var attendance = AttendanceCohortCalculator.Calculate(registers, codes, pupils, groups);
        return SchoolAggregateCalculator.Calculate(
            tenant.Id,
            tenant.Slug.Value,
            tenant.Name,
            attendance,
            pupils.Count,
            openIncidents,
            fsm,
            outstanding);
    }
}
