using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record GetPupilQuery(Guid PupilId);

public sealed class GetPupilHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;

    public GetPupilHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
    }

    public async Task<Result<PupilDto>> HandleAsync(
        GetPupilQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        return Result.Success(PupilMapper.ToFilteredDto(pupil, _currentUser.Roles));
    }
}
