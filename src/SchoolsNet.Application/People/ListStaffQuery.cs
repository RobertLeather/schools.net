using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record ListStaffQuery;

public sealed class ListStaffHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffRepository _staff;

    public ListStaffHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStaffRepository staff)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _staff = staff;
    }

    public async Task<Result<IReadOnlyList<StaffDto>>> HandleAsync(
        ListStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<StaffDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<StaffDto>>(
                AppErrorCodes.Unauthorized,
                "Not authenticated.");
        }

        var staff = await _staff.ListAsync(cancellationToken);
        var dtos = staff
            .Where(s => !s.IsDeleted)
            .Select(PupilMapper.ToDto)
            .ToList();

        return Result.Success<IReadOnlyList<StaffDto>>(dtos);
    }
}
