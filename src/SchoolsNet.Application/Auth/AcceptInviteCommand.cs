using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record AcceptInviteCommand(
    string Token,
    string DisplayName,
    string Password,
    string PreferredLanguage = "en");

public sealed class AcceptInviteHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ISchoolUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditWriter _audit;

    public AcceptInviteHandler(
        ICurrentTenant currentTenant,
        ISchoolUserRepository users,
        IPasswordHasher passwordHasher,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _users = users;
        _passwordHasher = passwordHasher;
        _audit = audit;
    }

    public async Task<Result<MeDto>> HandleAsync(
        AcceptInviteCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<MeDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (string.IsNullOrWhiteSpace(command.Token))
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteInvalid, "Invite token is required.");
        }

        if (string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result.Failure<MeDto>(AppErrorCodes.ValidationFailed, "Display name is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Password))
        {
            return Result.Failure<MeDto>(AppErrorCodes.ValidationFailed, "Password is required.");
        }

        var tokenHash = InviteTokenHasher.Hash(command.Token.Trim());
        var invite = await _users.GetInviteByTokenHashAsync(tokenHash, cancellationToken);
        if (invite is null)
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteInvalid, "Invite is invalid.");
        }

        if (invite.AcceptedAt is not null)
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteInvalid, "Invite has already been accepted.");
        }

        if (invite.IsExpired)
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteExpired, "Invite has expired.");
        }

        var existing = await _users.GetByEmailAsync(invite.Email, cancellationToken);
        if (existing is not null && !existing.IsDeleted)
        {
            return Result.Failure<MeDto>(AppErrorCodes.Conflict, "A user with this email already exists.");
        }

        var role = await _users.GetRoleByIdAsync(invite.RoleId, cancellationToken);
        if (role is null)
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteInvalid, "Invite role is no longer available.");
        }

        var passwordHash = _passwordHasher.Hash(command.Password);
        UserAccount user;
        try
        {
            user = UserAccount.CreateFromInvite(
                invite.Email,
                command.DisplayName,
                passwordHash,
                command.PreferredLanguage);
            user.AssignRole(role.Name);
            invite.Accept();
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<MeDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<MeDto>(AppErrorCodes.InviteInvalid, ex.Message);
        }

        await _users.AddAsync(user, cancellationToken);
        await _users.AddRoleAssignmentAsync(UserRoleAssignment.Create(user.Id, role.Id), cancellationToken);
        await _users.UpdateInviteAsync(invite, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "auth.invite_accepted",
                "Invite",
                "Invite accepted and user account created.",
                actorUserId: user.Id,
                actorEmail: user.Email,
                entityId: invite.Id),
            cancellationToken);

        return Result.Success(
            new MeDto(
                user.Id,
                user.Email,
                user.DisplayName,
                user.Roles.ToList(),
                user.PreferredLanguage));
    }
}
