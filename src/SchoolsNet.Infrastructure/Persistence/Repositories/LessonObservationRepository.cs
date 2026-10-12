using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Observe;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class LessonObservationRepository : ILessonObservationRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public LessonObservationRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<LessonObservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.LessonObservations.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LessonObservation>> ListAsync(
        Guid? improvementPriorityId,
        CancellationToken cancellationToken = default)
    {
        var query = Db.LessonObservations.AsQueryable();
        if (improvementPriorityId is not null)
        {
            query = query.Where(o => o.ImprovementPriorityId == improvementPriorityId);
        }

        return await query
            .OrderByDescending(o => o.ObservedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(LessonObservation observation, CancellationToken cancellationToken = default)
    {
        Db.LessonObservations.Add(observation);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
