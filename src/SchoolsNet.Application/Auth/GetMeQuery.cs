using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;

namespace SchoolsNet.Application.Auth;

public sealed record GetMeQuery;

public sealed class GetMeHandler
{
    private readonly ICurrentUser _currentUser;

    public GetMeHandler(ICurrentUser currentUser) => _currentUser = currentUser;

    public Task<Result<MeDto>> HandleAsync(
        GetMeQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Task.FromResult(
                Result.Failure<MeDto>(AppErrorCodes.Unauthorized, "Not authenticated."));
        }

        var dto = new MeDto(
            _currentUser.UserId.Value,
            _currentUser.Email ?? string.Empty,
            _currentUser.DisplayName ?? string.Empty,
            _currentUser.Roles.ToList(),
            _currentUser.PreferredLanguage);

        return Task.FromResult(Result.Success(dto));
    }
}
