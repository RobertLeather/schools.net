using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record LoginCommand(string Email, string Password);

public sealed class LoginHandler
{
    public const int MaxFailedAttempts = 5;
    public const int LockoutMinutes = 15;
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    private readonly ICurrentTenant _currentTenant;
    private readonly ISchoolUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ISessionStore _sessions;
    private readonly IAuditWriter _audit;

    public LoginHandler(
        ICurrentTenant currentTenant,
        ISchoolUserRepository users,
        IPasswordHasher passwordHasher,
        ISessionStore sessions,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _users = users;
        _passwordHasher = passwordHasher;
        _sessions = sessions;
        _audit = audit;
    }

    public async Task<Result<SessionDto>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved || _currentTenant.TenantId is null)
        {
            return Result.Failure<SessionDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password))
        {
            return Result.Failure<SessionDto>(AppErrorCodes.ValidationFailed, "Email and password are required.");
        }

        var user = await _users.GetByEmailAsync(command.Email.Trim(), cancellationToken);
        if (user is null || user.IsDeleted || string.IsNullOrEmpty(user.PasswordHash))
        {
            return Result.Failure<SessionDto>(AppErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        if (user.IsCurrentlyLockedOut())
        {
            await _users.UpdateAsync(user, cancellationToken);
            return Result.Failure<SessionDto>(AppErrorCodes.AccountLocked, "Account is locked.");
        }

        if (!_passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(MaxFailedAttempts, LockoutMinutes);
            await _users.UpdateAsync(user, cancellationToken);

            await _audit.WriteAsync(
                AuditEvent.Create(
                    "auth.login_failed",
                    "UserAccount",
                    "Failed login attempt.",
                    actorEmail: user.Email,
                    entityId: user.Id),
                cancellationToken);

            if (user.IsCurrentlyLockedOut())
            {
                return Result.Failure<SessionDto>(AppErrorCodes.AccountLocked, "Account is locked.");
            }

            return Result.Failure<SessionDto>(AppErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        user.RecordSuccessfulLogin();
        await _users.UpdateAsync(user, cancellationToken);

        var roles = await ResolveRoleNamesAsync(user.Id, user.Roles, cancellationToken);
        var session = await _sessions.CreateAsync(
            user.Id,
            _currentTenant.TenantId.Value,
            user.Email,
            user.DisplayName,
            roles,
            user.PreferredLanguage,
            SessionLifetime,
            cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "auth.login",
                "UserAccount",
                "User logged in.",
                actorUserId: user.Id,
                actorEmail: user.Email,
                entityId: user.Id),
            cancellationToken);

        return Result.Success(ToDto(session));
    }

    internal static SessionDto ToDto(SessionRecord session) =>
        new(
            session.SessionId,
            session.UserId,
            session.Email,
            session.DisplayName,
            session.Roles,
            session.PreferredLanguage,
            session.ExpiresAt);

    private async Task<IReadOnlyList<string>> ResolveRoleNamesAsync(
        Guid userId,
        IReadOnlyCollection<string> aggregateRoles,
        CancellationToken cancellationToken)
    {
        if (aggregateRoles.Count > 0)
        {
            return aggregateRoles.ToList();
        }

        var assignments = await _users.GetRoleAssignmentsAsync(userId, cancellationToken);
        if (assignments.Count == 0)
        {
            return Array.Empty<string>();
        }

        var names = new List<string>();
        foreach (var assignment in assignments)
        {
            var role = await _users.GetRoleByIdAsync(assignment.RoleId, cancellationToken);
            if (role is not null)
            {
                names.Add(role.Name);
            }
        }

        return names;
    }
}
