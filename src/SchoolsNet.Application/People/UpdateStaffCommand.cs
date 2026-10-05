using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record UpdateStaffCommand(
    Guid StaffId,
    string GivenName,
    string FamilyName,
    string? PreferredName = null,
    string? Email = null,
    string? StaffCode = null,
    DateOnly? StartDate = null,
    string? EmploymentStatus = null);

public sealed class UpdateStaffHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffRepository _staff;
    private readonly IAuditWriter _audit;

    public UpdateStaffHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStaffRepository staff,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _staff = staff;
        _audit = audit;
    }

    public async Task<Result<StaffDto>> HandleAsync(
        UpdateStaffCommand command,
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

        var staff = await _staff.GetByIdAsync(command.StaffId, cancellationToken);
        if (staff is null || staff.IsDeleted)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.NotFound, "Staff member was not found.");
        }

        PersonName name;
        try
        {
            name = PersonName.Create(command.GivenName, command.FamilyName, command.PreferredName);
            staff.Update(
                name,
                command.Email,
                command.StaffCode,
                command.StartDate,
                command.EmploymentStatus ?? staff.EmploymentStatus);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _staff.UpdateAsync(staff, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "staff.updated",
                "StaffMember",
                $"Staff {staff.Name.DisplayName} updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: staff.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToDto(staff));
    }
}
