using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record CompleteOidcLoginCommand(string? Code, string? State);

public sealed record CompletedOidcLogin(SessionDto Session, string TenantSlug, string ReturnPath);

public sealed class CompleteOidcLoginHandler
{
    private readonly ISchoolUserRepository _users;
    private readonly IOidcProtocolClient _oidc;
    private readonly IOidcLoginStateStore _states;
    private readonly ISessionStore _sessions;
    private readonly IAuditWriter _audit;

    public CompleteOidcLoginHandler(
        ISchoolUserRepository users,
        IOidcProtocolClient oidc,
        IOidcLoginStateStore states,
        ISessionStore sessions,
        IAuditWriter audit)
    {
        _users = users;
        _oidc = oidc;
        _states = states;
        _sessions = sessions;
        _audit = audit;
    }

    public async Task<Result<CompletedOidcLogin>> HandleAsync(
        CompleteOidcLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Code) || string.IsNullOrWhiteSpace(command.State))
        {
            return Result.Failure<CompletedOidcLogin>(AppErrorCodes.OidcInvalidState, "Missing authorization code or state.");
        }

        var loginState = await _states.TakeAsync(command.State.Trim(), cancellationToken);
        if (loginState is null || loginState.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Result.Failure<CompletedOidcLogin>(AppErrorCodes.OidcInvalidState, "The sign-on request expired or was invalid.");
        }

        var config = await _users.GetIdpConfigByIdAsync(loginState.IdpConfigId, cancellationToken);
        if (config is null || !config.IsEnabled || config.ProviderType != IdpProviderType.Oidc)
        {
            return Result.Failure<CompletedOidcLogin>(AppErrorCodes.OidcNotConfigured, "OIDC provider is not available.");
        }

        var claimsResult = await _oidc.ExchangeAuthorizationCodeAsync(
            new OidcCodeExchangeRequest(
                config.Authority!,
                config.BackchannelAuthority,
                config.ClientId!,
                config.ClientSecret,
                loginState.RedirectUri,
                command.Code.Trim(),
                loginState.CodeVerifier,
                loginState.Nonce),
            cancellationToken);

        if (!claimsResult.Succeeded || claimsResult.Value is null)
        {
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "auth.oidc_login_failed",
                    "UserAccount",
                    "OIDC token exchange or validation failed."),
                cancellationToken);

            return Result.Failure<CompletedOidcLogin>(
                claimsResult.ErrorCode ?? AppErrorCodes.OidcFailed,
                claimsResult.ErrorMessage ?? "OIDC login failed.");
        }

        var claims = claimsResult.Value;
        var user = await _users.GetByEmailAsync(claims.Email, cancellationToken);
        var provisioned = false;
        if (user is null)
        {
            user = UserAccount.CreateFromExternalIdp(claims.Email, claims.DisplayName);
            await _users.AddAsync(user, cancellationToken);

            var staffRole = await _users.GetRoleByNameAsync(RoleNames.Staff, cancellationToken);
            if (staffRole is not null)
            {
                await _users.AddRoleAssignmentAsync(
                    UserRoleAssignment.Create(user.Id, staffRole.Id),
                    cancellationToken);
            }

            provisioned = true;
        }

        if (user.IsDeleted)
        {
            return Result.Failure<CompletedOidcLogin>(AppErrorCodes.InvalidCredentials, "Account is not available.");
        }

        if (user.IsCurrentlyLockedOut())
        {
            await _users.UpdateAsync(user, cancellationToken);
            return Result.Failure<CompletedOidcLogin>(AppErrorCodes.AccountLocked, "Account is locked.");
        }

        user.RecordSuccessfulLogin();
        await _users.UpdateAsync(user, cancellationToken);

        var roles = await ResolveRoleNamesAsync(user.Id, user.Roles, cancellationToken);
        var session = await _sessions.CreateAsync(
            user.Id,
            loginState.TenantId,
            user.Email,
            user.DisplayName,
            roles,
            user.PreferredLanguage,
            LoginHandler.SessionLifetime,
            cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                provisioned ? "auth.oidc_user_provisioned" : "auth.oidc_login",
                "UserAccount",
                provisioned ? "User provisioned from OIDC and signed in." : "User signed in via OIDC.",
                actorUserId: user.Id,
                actorEmail: user.Email,
                entityId: user.Id),
            cancellationToken);

        return Result.Success(
            new CompletedOidcLogin(
                SessionDto.From(session, user.PreferredTheme),
                loginState.TenantSlug,
                loginState.ReturnPath));
    }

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
