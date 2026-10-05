using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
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
    string? YearGroup = null,
    string? RegistrationGroup = null);

public sealed class UpdatePupilHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public UpdatePupilHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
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

        pupil.UpdateIdentity(name, command.DateOfBirth, command.Upn);
        pupil.AssignGroups(command.YearGroup, command.RegistrationGroup);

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

        return Result.Success(PupilMapper.ToDto(pupil));
    }
}
