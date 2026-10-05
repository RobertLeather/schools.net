using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record ListContactsQuery;

public sealed class ListContactsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IContactRepository _contacts;

    public ListContactsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IContactRepository contacts)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _contacts = contacts;
    }

    public async Task<Result<IReadOnlyList<ContactDto>>> HandleAsync(
        ListContactsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<ContactDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<ContactDto>>(
                AppErrorCodes.Unauthorized,
                "Not authenticated.");
        }

        var contacts = await _contacts.ListAsync(cancellationToken);
        var dtos = contacts
            .Where(c => !c.IsDeleted)
            .Select(PupilMapper.ToDto)
            .ToList();

        return Result.Success<IReadOnlyList<ContactDto>>(dtos);
    }
}
