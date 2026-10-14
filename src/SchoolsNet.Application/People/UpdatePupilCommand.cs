using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record UpdatePupilCommand(
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? PreferredName = null,
    DateOnly? DateOfBirth = null,
    string? Upn = null,
    Guid? YearId = null,
    string? RegistrationGroup = null,
    string? SendFlags = null,
    string? SafeguardingNotes = null);

public sealed class UpdatePupilHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly ISchoolYearRepository _years;
    private readonly IAuditWriter _audit;

    public UpdatePupilHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        ISchoolYearRepository years,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _years = years;
        _audit = audit;
    }

    public async Task<Result<PupilDto>> HandleAsync(
        UpdatePupilCommand command,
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

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        PersonName name;
        try
        {
            name = PersonName.Create(command.GivenName, command.FamilyName, command.PreferredName);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var year = await PupilYearResolver.ResolveAsync(
            command.YearId,
            _currentTenant,
            _years,
            cancellationToken);
        if (!year.Succeeded)
        {
            return Result.Failure<PupilDto>(year.ErrorCode!, year.ErrorMessage!);
        }

        var upn = RoleFieldFilter.CanSeeAdminFields(_currentUser.Roles) ? command.Upn : pupil.Upn;
        pupil.UpdateIdentity(name, command.DateOfBirth, upn);
        pupil.AssignGroups(year.Value?.Id, command.RegistrationGroup, year.Value?.Name);
        if (RoleFieldFilter.CanSeeProtectedFields(_currentUser.Roles))
        {
            pupil.SetProtectedInformation(command.SendFlags, command.SafeguardingNotes);
        }

        await _pupils.UpdateAsync(pupil, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "pupil.updated",
                "Pupil",
                $"Pupil {pupil.Name.DisplayName} updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: pupil.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToFilteredDto(pupil, _currentUser.Roles));
    }
}
