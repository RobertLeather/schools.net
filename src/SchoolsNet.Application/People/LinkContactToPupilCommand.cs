using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record LinkContactToPupilCommand(
    Guid PupilId,
    Guid ContactId,
    string Relationship,
    int Priority = 1,
    bool HasParentalResponsibility = false);

public sealed class LinkContactToPupilHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly IContactRepository _contacts;
    private readonly IAuditWriter _audit;

    public LinkContactToPupilHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        IContactRepository contacts,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _contacts = contacts;
        _audit = audit;
    }

    public async Task<Result<PupilContactLinkDto>> HandleAsync(
        LinkContactToPupilCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<PupilContactLinkDto>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<PupilContactLinkDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<PupilContactLinkDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        var contact = await _contacts.GetByIdAsync(command.ContactId, cancellationToken);
        if (contact is null || contact.IsDeleted)
        {
            return Result.Failure<PupilContactLinkDto>(AppErrorCodes.NotFound, "Contact was not found.");
        }

        PupilContactLink link;
        try
        {
            link = PupilContactLink.Create(
                command.PupilId,
                command.ContactId,
                command.Relationship,
                command.Priority,
                command.HasParentalResponsibility);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<PupilContactLinkDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _pupils.AddContactLinkAsync(link, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "pupil.contact_linked",
                "PupilContactLink",
                $"Contact linked to pupil with relationship {link.Relationship}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: link.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToDto(link));
    }
}
