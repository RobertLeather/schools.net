using SchoolsNet.Domain.Identity;

namespace SchoolsNet.Domain.Ports;

public interface ISchoolUserRepository
{
    Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserAccount?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task AddAsync(UserAccount user, CancellationToken cancellationToken = default);

    Task UpdateAsync(UserAccount user, CancellationToken cancellationToken = default);

    Task AddRoleAssignmentAsync(UserRoleAssignment assignment, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserRoleAssignment>> GetRoleAssignmentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SchoolRole>> ListRolesAsync(CancellationToken cancellationToken = default);

    Task<SchoolRole?> GetRoleByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<SchoolRole?> GetRoleByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Invite?> GetInviteByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task AddInviteAsync(Invite invite, CancellationToken cancellationToken = default);

    Task UpdateInviteAsync(Invite invite, CancellationToken cancellationToken = default);

    Task AddIdpConfigAsync(IdpConfig config, CancellationToken cancellationToken = default);

    Task<IdpConfig?> GetIdpConfigByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IdpConfig>> ListIdpConfigsAsync(CancellationToken cancellationToken = default);
}
