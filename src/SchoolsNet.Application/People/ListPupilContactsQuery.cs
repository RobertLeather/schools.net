using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.People;

public sealed record ListPupilContactsQuery(Guid PupilId);

public sealed class ListPupilContactsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IPupilRepository _pupils;
    private readonly IContactRepository _contacts;

    public ListPupilContactsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IPupilRepository pupils,
        IContactRepository contacts)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _pupils = pupils;
        _contacts = contacts;
    }

    public async Task<Result<IReadOnlyList<PupilContactViewDto>>> HandleAsync(
        ListPupilContactsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<PupilContactViewDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<PupilContactViewDto>>(
                AppErrorCodes.Unauthorized,
                "Not authenticated.");
        }

        var pupil = await _pupils.GetByIdAsync(query.PupilId, cancellationToken);
        if (pupil is null || pupil.IsDeleted)
        {
            return Result.Failure<IReadOnlyList<PupilContactViewDto>>(
                AppErrorCodes.NotFound,
                "Pupil was not found.");
        }

        var links = await _pupils.GetContactLinksAsync(query.PupilId, cancellationToken);
        var contacts = await _contacts.GetByIdsAsync(links.Select(l => l.ContactId), cancellationToken);
        var byId = contacts.ToDictionary(c => c.Id);

        var views = new List<PupilContactViewDto>();
        foreach (var link in links)
        {
            if (!byId.TryGetValue(link.ContactId, out var contact) || contact.IsDeleted)
            {
                continue;
            }

            views.Add(new PupilContactViewDto(
                link.Id,
                contact.Id,
                contact.Name.GivenName,
                contact.Name.FamilyName,
                contact.Name.PreferredName,
                contact.Email,
                contact.Phone,
                link.Relationship,
                link.Priority,
                link.HasParentalResponsibility));
        }

        return Result.Success<IReadOnlyList<PupilContactViewDto>>(views);
    }
}
