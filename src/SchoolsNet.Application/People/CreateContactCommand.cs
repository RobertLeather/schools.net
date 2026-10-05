using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record CreateContactCommand(
    string GivenName,
    string FamilyName,
    string? PreferredName = null,
    string? Email = null,
    string? Phone = null);

public sealed class CreateContactHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IContactRepository _contacts;
    private readonly IAuditWriter _audit;

    public CreateContactHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IContactRepository contacts,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _contacts = contacts;
        _audit = audit;
    }

    public async Task<Result<ContactDto>> HandleAsync(
        CreateContactCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<ContactDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<ContactDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        PersonName name;
        try
        {
            name = PersonName.Create(command.GivenName, command.FamilyName, command.PreferredName);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ContactDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var contact = Contact.Create(name, command.Email, command.Phone);
        await _contacts.AddAsync(contact, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "contact.created",
                "Contact",
                $"Contact {contact.Name.DisplayName} created.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: contact.Id),
            cancellationToken);

        return Result.Success(PupilMapper.ToDto(contact));
    }
}
