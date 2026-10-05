using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record CreateInviteCommand(
    string Email,
    string RoleName,
    int ExpiryDays = 7);

public sealed record InviteDto(
    Guid InviteId,
    string Email,
    string RoleName,
    DateTimeOffset ExpiresAt,
    string Token);

public sealed class CreateInviteHandler
{
    private static readonly HashSet<string> AdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        RoleNames.PlatformOperator,
        RoleNames.Headteacher,
        RoleNames.Slt,
        RoleNames.SchoolBusinessManager
    };

    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolUserRepository _users;
    private readonly IAuditWriter _audit;

    public CreateInviteHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ISchoolUserRepository users,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _users = users;
        _audit = audit;
    }

    public async Task<Result<InviteDto>> HandleAsync(
        CreateInviteCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        if (!_currentUser.Roles.Any(r => AdminRoles.Contains(r)))
        {
            return Result.Failure<InviteDto>(AppErrorCodes.Forbidden, "Insufficient permissions to create invites.");
        }

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return Result.Failure<InviteDto>(AppErrorCodes.ValidationFailed, "Email is required.");
        }

        if (string.IsNullOrWhiteSpace(command.RoleName))
        {
            return Result.Failure<InviteDto>(AppErrorCodes.ValidationFailed, "Role name is required.");
        }

        if (command.ExpiryDays < 1)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.ValidationFailed, "Expiry days must be at least 1.");
        }

        var role = await _users.GetRoleByNameAsync(command.RoleName.Trim(), cancellationToken);
        if (role is null)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.ValidationFailed, "Role was not found.");
        }

        var existing = await _users.GetByEmailAsync(command.Email.Trim(), cancellationToken);
        if (existing is not null && !existing.IsDeleted)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.Conflict, "A user with this email already exists.");
        }

        var token = InviteTokenHasher.GenerateToken();
        var tokenHash = InviteTokenHasher.Hash(token);
        var expiresAt = DateTimeOffset.UtcNow.AddDays(command.ExpiryDays);

        Invite invite;
        try
        {
            invite = Invite.Create(
                command.Email,
                tokenHash,
                role.Id,
                expiresAt,
                _currentUser.UserId.Value);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<InviteDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _users.AddInviteAsync(invite, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "auth.invite_created",
                "Invite",
                $"Invite created for {invite.Email} with role {role.Name}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: invite.Id),
            cancellationToken);

        return Result.Success(
            new InviteDto(invite.Id, invite.Email, role.Name, invite.ExpiresAt, token));
    }
}
