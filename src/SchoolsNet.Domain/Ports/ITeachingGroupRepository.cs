using SchoolsNet.Domain.Organisation;

namespace SchoolsNet.Domain.Ports;

public interface ITeachingGroupRepository
{
    Task<TeachingGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeachingGroup>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(TeachingGroup group, CancellationToken cancellationToken = default);

    Task UpdateAsync(TeachingGroup group, CancellationToken cancellationToken = default);

    Task AddMembershipAsync(GroupMembership membership, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMembership>> ListMembershipsAsync(
        Guid teachingGroupId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GroupMembership>> ListMembershipsForPupilAsync(
        Guid pupilId,
        CancellationToken cancellationToken = default);
}
