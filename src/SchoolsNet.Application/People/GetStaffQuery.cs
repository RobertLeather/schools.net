using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record GetStaffQuery(Guid StaffId);

public sealed class GetStaffHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffRepository _staff;

    public GetStaffHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStaffRepository staff)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _staff = staff;
    }

    public async Task<Result<StaffDto>> HandleAsync(
        GetStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var staff = await _staff.GetByIdAsync(query.StaffId, cancellationToken);
        if (staff is null || staff.IsDeleted)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.NotFound, "Staff member was not found.");
        }

        return Result.Success(PupilMapper.ToDto(staff));
    }
}
