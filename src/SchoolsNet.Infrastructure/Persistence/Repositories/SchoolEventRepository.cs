using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Events;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SchoolEventRepository : ISchoolEventRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SchoolEventRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<SchoolEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var schoolEvent = await Db.SchoolEvents.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (schoolEvent is null)
        {
            return null;
        }

        await HydrateAsync(schoolEvent, cancellationToken);
        return schoolEvent;
    }

    public async Task<IReadOnlyList<SchoolEvent>> ListAsync(CancellationToken cancellationToken = default)
    {
        var events = await Db.SchoolEvents
            .OrderBy(e => e.StartsAt)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(events, cancellationToken);
        return events;
    }

    public async Task AddAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default)
    {
        Db.SchoolEvents.Add(schoolEvent);
        SyncChildren(schoolEvent);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken = default)
    {
        Db.SchoolEvents.Update(schoolEvent);
        SyncChildren(schoolEvent);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(SchoolEvent schoolEvent, CancellationToken cancellationToken)
    {
        var assignments = await Db.EventAssignments
            .Where(a => a.EventId == schoolEvent.Id)
            .ToListAsync(cancellationToken);
        schoolEvent.Hydrate(assignments);
    }

    private async Task HydrateManyAsync(IReadOnlyList<SchoolEvent> events, CancellationToken cancellationToken)
    {
        if (events.Count == 0)
        {
            return;
        }

        var ids = events.Select(e => e.Id).ToList();
        var assignments = await Db.EventAssignments
            .Where(a => ids.Contains(a.EventId))
            .ToListAsync(cancellationToken);
        var byEvent = assignments.GroupBy(a => a.EventId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var schoolEvent in events)
        {
            schoolEvent.Hydrate(byEvent.GetValueOrDefault(schoolEvent.Id) ?? []);
        }
    }

    private void SyncChildren(SchoolEvent schoolEvent)
    {
        foreach (var assignment in schoolEvent.Assignments)
        {
            if (Db.Entry(assignment).State == EntityState.Detached)
            {
                Db.EventAssignments.Add(assignment);
            }
        }
    }
}
