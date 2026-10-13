using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record CreatePupilCommand(
    string GivenName,
    string FamilyName,
    string? PreferredName = null,
    DateOnly? DateOfBirth = null,
    string? Upn = null,
    string? YearGroup = null,
    string? RegistrationGroup = null,
    string? Status = null);

public sealed class CreatePupilHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public CreatePupilHandler(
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
        CreatePupilCommand command,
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

        PersonName name;
        try
        {
            name = PersonName.Create(command.GivenName, command.FamilyName, command.PreferredName);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<PupilDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var status = string.IsNullOrWhiteSpace(command.Status)
            ? PupilStatuses.Active
            : command.Status.Trim();
        if (!PupilStatuses.All.Contains(status, StringComparer.OrdinalIgnoreCase))
        {
            return Result.Failure<PupilDto>(AppErrorCodes.ValidationFailed, "Status is not recognised.");
        }

        var pupil = Pupil.Create(
            name,
            command.DateOfBirth,
            command.Upn,
            command.YearGroup,
            command.RegistrationGroup,
            status);

        await _pupils.AddAsync(pupil, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "pupil.created",
                "Pupil",
                $"Pupil {pupil.Name.DisplayName} created.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: pupil.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToFilteredDto(pupil, _currentUser.Roles));
    }
}
