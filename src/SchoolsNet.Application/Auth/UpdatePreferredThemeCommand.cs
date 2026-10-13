using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record UpdatePreferredThemeCommand(string Theme);

public sealed class UpdatePreferredThemeHandler
{
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolUserRepository _users;
    private readonly IAuditWriter _audit;

    public UpdatePreferredThemeHandler(
        ICurrentUser currentUser,
        ISchoolUserRepository users,
        IAuditWriter audit)
    {
        _currentUser = currentUser;
        _users = users;
        _audit = audit;
    }

    public async Task<Result<MeDto>> HandleAsync(
        UpdatePreferredThemeCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result.Failure<MeDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        if (!UiThemes.IsSupported(command.Theme))
        {
            return Result.Failure<MeDto>(AppErrorCodes.ValidationFailed, "Theme must be light or dark.");
        }

        var user = await _users.GetByIdAsync(_currentUser.UserId.Value, cancellationToken);
        if (user is null || user.IsDeleted)
        {
            return Result.Failure<MeDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        user.SetPreferredTheme(command.Theme);
        await _users.UpdateAsync(user, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "auth.preferred_theme_updated",
                "UserAccount",
                $"Preferred theme set to {user.PreferredTheme}.",
                actorUserId: user.Id,
                actorEmail: user.Email,
                entityId: user.Id),
            cancellationToken);

        return Result.Success(
            new MeDto(
                user.Id,
                user.Email,
                user.DisplayName,
                _currentUser.Roles.ToList(),
                user.PreferredLanguage,
                user.PreferredTheme));
    }
}
