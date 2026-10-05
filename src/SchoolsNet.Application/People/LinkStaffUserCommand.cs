using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record LinkStaffUserCommand(Guid StaffId, Guid UserAccountId);

public sealed class LinkStaffUserHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffRepository _staff;
    private readonly ISchoolUserRepository _users;
    private readonly IAuditWriter _audit;

    public LinkStaffUserHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStaffRepository staff,
        ISchoolUserRepository users,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _staff = staff;
        _users = users;
        _audit = audit;
    }

    public async Task<Result<StaffDto>> HandleAsync(
        LinkStaffUserCommand command,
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

        if (!RoleFieldFilter.IsSchoolAdmin(_currentUser.Roles))
        {
            return Result.Failure<StaffDto>(AppErrorCodes.Forbidden, "Insufficient permissions to link a user account.");
        }

        var staff = await _staff.GetByIdAsync(command.StaffId, cancellationToken);
        if (staff is null || staff.IsDeleted)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.NotFound, "Staff member was not found.");
        }

        var user = await _users.GetByIdAsync(command.UserAccountId, cancellationToken);
        if (user is null || user.IsDeleted)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.NotFound, "User account was not found.");
        }

        staff.LinkUserAccount(command.UserAccountId);
        await _staff.UpdateAsync(staff, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "staff.user_linked",
                "StaffMember",
                "Staff member linked to user account.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: staff.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToDto(staff));
    }
}
