using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class TeachingGroupRepository : ITeachingGroupRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public TeachingGroupRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.TeachingGroups.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.TeachingGroups.OrderBy(g => g.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default)
    {
        Db.TeachingGroups.Add(group);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default)
    {
        Db.TeachingGroups.Update(group);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default)
    {
        Db.GroupMemberships.Add(membership);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(
        Guid teachingGroupId,
        CancellationToken cancellationToken = default) =>
        await Db.GroupMemberships
            .Where(m => m.TeachingGroupId == teachingGroupId)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default) =>
        await Db.GroupMemberships
            .Where(m => m.PupilId == pupilId)
            .ToListAsync(cancellationToken);
}
