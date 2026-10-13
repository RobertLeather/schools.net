using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record GetMeQuery;

public sealed class GetMeHandler
{
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolUserRepository _users;

    public GetMeHandler(ICurrentUser currentUser, ISchoolUserRepository users)
    {
        _currentUser = currentUser;
        _users = users;
    }

    public async Task<Result<MeDto>> HandleAsync(
        GetMeQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result.Failure<MeDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var user = await _users.GetByIdAsync(_currentUser.UserId.Value, cancellationToken);
        var language = user?.PreferredLanguage ?? _currentUser.PreferredLanguage;
        var theme = user?.PreferredTheme ?? UiThemes.Light;

        return Result.Success(
            new MeDto(
                _currentUser.UserId.Value,
                _currentUser.Email ?? string.Empty,
                _currentUser.DisplayName ?? string.Empty,
                _currentUser.Roles.ToList(),
                language,
                theme));
    }
}
