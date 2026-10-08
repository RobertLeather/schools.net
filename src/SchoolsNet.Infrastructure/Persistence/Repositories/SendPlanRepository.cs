using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SendPlanRepository : ISendPlanRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SendPlanRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<SendPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.SendPlans.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SendPlan>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.SendPlans.OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SendPlan>> ListForPupilAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default) =>
        await Db.SendPlans
            .Where(p => p.PupilId == pupilId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(SendPlan plan, CancellationToken cancellationToken = default)
    {
        Db.SendPlans.Add(plan);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SendPlan plan, CancellationToken cancellationToken = default)
    {
        Db.SendPlans.Update(plan);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
