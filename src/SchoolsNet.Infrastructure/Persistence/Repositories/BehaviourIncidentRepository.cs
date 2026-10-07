using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Behaviour;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class BehaviourIncidentRepository : IBehaviourIncidentRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public BehaviourIncidentRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<BehaviourIncident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var incident = await Db.BehaviourIncidents.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (incident is null)
        {
            return null;
        }

        await HydrateAsync(incident, cancellationToken);
        return incident;
    }

    public async Task<IReadOnlyList<BehaviourIncident>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        string? category,
        string? status,
        Guid? pupilId,
        CancellationToken cancellationToken = default)
    {
        var query = Db.BehaviourIncidents.AsQueryable();
        if (from is not null)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(i => i.OccurredAt >= fromDt);
        }

        if (to is not null)
        {
            var toDt = to.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(i => i.OccurredAt <= toDt);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(i => i.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(i => i.Status == status);
        }

        if (pupilId is not null)
        {
            var incidentIds = Db.BehaviourInvolvements
                .Where(v => v.PupilId == pupilId)
                .Select(v => v.IncidentId);
            query = query.Where(i => incidentIds.Contains(i.Id));
        }

        var incidents = await query
            .OrderByDescending(i => i.OccurredAt)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(incidents, cancellationToken);
        return incidents;
    }

    public async Task AddAsync(BehaviourIncident incident, CancellationToken cancellationToken = default)
    {
        Db.BehaviourIncidents.Add(incident);
        SyncChildren(incident);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BehaviourIncident incident, CancellationToken cancellationToken = default)
    {
        Db.BehaviourIncidents.Update(incident);
        SyncChildren(incident);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(BehaviourIncident incident, CancellationToken cancellationToken)
    {
        var involvements = await Db.BehaviourInvolvements
            .Where(v => v.IncidentId == incident.Id)
            .ToListAsync(cancellationToken);
        var outcomes = await Db.BehaviourOutcomes
            .Where(o => o.IncidentId == incident.Id)
            .OrderBy(o => o.RecordedAt)
            .ToListAsync(cancellationToken);
        incident.Hydrate(involvements, outcomes);
    }

    private async Task HydrateManyAsync(IReadOnlyList<BehaviourIncident> incidents, CancellationToken cancellationToken)
    {
        if (incidents.Count == 0)
        {
            return;
        }

        var ids = incidents.Select(i => i.Id).ToList();
        var involvements = await Db.BehaviourInvolvements
            .Where(v => ids.Contains(v.IncidentId))
            .ToListAsync(cancellationToken);
        var outcomes = await Db.BehaviourOutcomes
            .Where(o => ids.Contains(o.IncidentId))
            .OrderBy(o => o.RecordedAt)
            .ToListAsync(cancellationToken);
        var involvementsBy = involvements.GroupBy(v => v.IncidentId).ToDictionary(g => g.Key, g => g.ToList());
        var outcomesBy = outcomes.GroupBy(o => o.IncidentId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var incident in incidents)
        {
            incident.Hydrate(
                involvementsBy.GetValueOrDefault(incident.Id) ?? [],
                outcomesBy.GetValueOrDefault(incident.Id) ?? []);
        }
    }

    private void SyncChildren(BehaviourIncident incident)
    {
        foreach (var involvement in incident.Involvements)
        {
            if (Db.Entry(involvement).State == EntityState.Detached)
            {
                Db.BehaviourInvolvements.Add(involvement);
            }
        }

        foreach (var outcome in incident.Outcomes)
        {
            if (Db.Entry(outcome).State == EntityState.Detached)
            {
                Db.BehaviourOutcomes.Add(outcome);
            }
        }
    }
}
