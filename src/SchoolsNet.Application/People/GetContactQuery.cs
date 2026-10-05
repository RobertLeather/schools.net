using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record GetContactQuery(Guid ContactId);

public sealed class GetContactHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IContactRepository _contacts;

    public GetContactHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IContactRepository contacts)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _contacts = contacts;
    }

    public async Task<Result<ContactDto>> HandleAsync(
        GetContactQuery query,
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

        var contact = await _contacts.GetByIdAsync(query.ContactId, cancellationToken);
        if (contact is null || contact.IsDeleted)
        {
            return Result.Failure<ContactDto>(AppErrorCodes.NotFound, "Contact was not found.");
        }

        return Result.Success(PupilMapper.ToDto(contact));
    }
}
