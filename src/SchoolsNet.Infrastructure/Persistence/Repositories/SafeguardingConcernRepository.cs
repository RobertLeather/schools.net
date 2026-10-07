using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SafeguardingConcernRepository : ISafeguardingConcernRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SafeguardingConcernRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<SafeguardingConcern?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.SafeguardingConcerns.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SafeguardingConcern>> ListForPupilAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default) =>
        await Db.SafeguardingConcerns
            .Where(c => c.PupilId == pupilId)
            .OrderByDescending(c => c.OccurredAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default)
    {
        Db.SafeguardingConcerns.Add(concern);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SafeguardingConcern concern, CancellationToken cancellationToken = default)
    {
        Db.SafeguardingConcerns.Update(concern);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
