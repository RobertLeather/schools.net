using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record ListPupilsQuery;

public sealed class ListPupilsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;

    public ListPupilsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<PupilDto>>> HandleAsync(
        ListPupilsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<PupilDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<PupilDto>>(
                AppErrorCodes.Unauthorized,
                "Not authenticated.");
        }

        var pupils = await _pupils.ListAsync(cancellationToken);
        var dtos = pupils
            .Where(p => !p.IsDeleted)
            .Select(p => PupilMapper.ToFilteredDto(p, _currentUser.Roles))
            .ToList();

        return Result.Success<IReadOnlyList<PupilDto>>(dtos);
    }
}
