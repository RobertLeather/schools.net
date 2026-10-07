using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class SchoolUserRepository : ISchoolUserRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public SchoolUserRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<UserAccount?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalised = email.Trim().ToLowerInvariant();
        return Db.Users.FirstOrDefaultAsync(u => u.Email == normalised, cancellationToken);
    }

    public async Task AddAsync(UserAccount user, CancellationToken cancellationToken = default)
    {
        Db.Users.Add(user);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(UserAccount user, CancellationToken cancellationToken = default)
    {
        Db.Users.Update(user);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRoleAssignmentAsync(UserRoleAssignment assignment, CancellationToken cancellationToken = default)
    {
        Db.UserRoles.Add(assignment);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserRoleAssignment>> GetRoleAssignmentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await Db.UserRoles.Where(a => a.UserId == userId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SchoolRole>> ListRolesAsync(CancellationToken cancellationToken = default) =>
        await Db.Roles.OrderBy(r => r.Name).ToListAsync(cancellationToken);

    public Task<SchoolRole?> GetRoleByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalised = name.Trim();
        return Db.Roles.FirstOrDefaultAsync(r => r.Name == normalised, cancellationToken);
    }

    public Task<SchoolRole?> GetRoleByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.Roles.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Invite?> GetInviteByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        Db.Invites.FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);

    public async Task AddInviteAsync(Invite invite, CancellationToken cancellationToken = default)
    {
        Db.Invites.Add(invite);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateInviteAsync(Invite invite, CancellationToken cancellationToken = default)
    {
        Db.Invites.Update(invite);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddIdpConfigAsync(IdpConfig config, CancellationToken cancellationToken = default)
    {
        Db.IdpConfigs.Add(config);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public Task<IdpConfig?> GetIdpConfigByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Db.IdpConfigs.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<IdpConfig>> ListIdpConfigsAsync(CancellationToken cancellationToken = default) =>
        await Db.IdpConfigs.OrderBy(c => c.Name).ToListAsync(cancellationToken);
}
