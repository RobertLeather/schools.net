using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record LogoutCommand(string SessionId);

public sealed class LogoutHandler
{
    private readonly ISessionStore _sessions;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _audit;

    public LogoutHandler(ISessionStore sessions, ICurrentUser currentUser, IAuditWriter audit)
    {
        _sessions = sessions;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<Result> HandleAsync(
        LogoutCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.SessionId))
        {
            return Result.Failure(AppErrorCodes.ValidationFailed, "Session id is required.");
        }

        var existing = await _sessions.GetAsync(command.SessionId.Trim(), cancellationToken);
        await _sessions.RevokeAsync(command.SessionId.Trim(), cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "auth.logout",
                "Session",
                "User logged out.",
                actorUserId: existing?.UserId ?? _currentUser.UserId,
                actorEmail: existing?.Email ?? _currentUser.Email),
            cancellationToken);

        return Result.Success();
    }
}
