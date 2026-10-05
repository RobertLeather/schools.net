using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record CreateStaffCommand(
    string GivenName,
    string FamilyName,
    string? PreferredName = null,
    string? Email = null,
    string? StaffCode = null,
    DateOnly? StartDate = null);

public sealed class CreateStaffHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStaffRepository _staff;
    private readonly IAuditWriter _audit;

    public CreateStaffHandler(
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
        CreateStaffCommand command,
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

        PersonName name;
        try
        {
            name = PersonName.Create(command.GivenName, command.FamilyName, command.PreferredName);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<StaffDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var staff = StaffMember.Create(name, command.Email, command.StaffCode, command.StartDate);
        await _staff.AddAsync(staff, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "staff.created",
                "StaffMember",
                $"Staff {staff.Name.DisplayName} created.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: staff.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToDto(staff));
    }
}
