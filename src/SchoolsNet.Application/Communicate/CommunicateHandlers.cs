using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Communicate;

public sealed record ListCommunicationAudiencesQuery;

public sealed class ListCommunicationAudiencesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly ITeachingGroupRepository _groups;
    private readonly ICustomRecipientListRepository _lists;

    public ListCommunicationAudiencesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        ITeachingGroupRepository groups,
        ICustomRecipientListRepository lists)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _groups = groups;
        _lists = lists;
    }

    public async Task<Result<CommunicationAudiencesDto>> HandleAsync(
        ListCommunicationAudiencesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CommunicationAudiencesDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewCommunicate(_currentUser.Roles))
        {
            return Result.Failure<CommunicationAudiencesDto>(AppErrorCodes.Forbidden, "Not permitted to view Communicate.");
        }

        var pupils = await _pupils.ListAsync(cancellationToken);
        var groups = await _groups.ListAsync(cancellationToken);
        var lists = await _lists.ListAsync(cancellationToken);
        var years = pupils
            .Where(p => !string.IsNullOrWhiteSpace(p.YearGroup))
            .GroupBy(p => p.YearGroup!, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key)
            .Select(g => new AudienceOptionDto(g.Key, g.Key, g.Count()))
            .ToList();
        var classes = new List<AudienceOptionDto>();
        var cohorts = new List<AudienceOptionDto>();
        foreach (var group in groups.OrderBy(g => g.Name))
        {
            var members = await _groups.ListMembershipsAsync(group.Id, cancellationToken);
            var option = new AudienceOptionDto(group.Id.ToString(), group.Name, members.Count);
            if (string.Equals(group.GroupType, GroupTypes.Year, StringComparison.OrdinalIgnoreCase))
            {
                cohorts.Add(option);
            }
            else
            {
                classes.Add(option);
            }
        }

        var custom = lists
            .OrderBy(l => l.Name)
            .Select(l => new AudienceOptionDto(l.Id.ToString(), l.Name, l.PupilIds.Count))
            .ToList();
        return Result.Success(new CommunicationAudiencesDto(years, classes, cohorts, custom));
    }
}

public sealed class PreviewAudienceHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly ITeachingGroupRepository _groups;
    private readonly IContactRepository _contacts;
    private readonly ICustomRecipientListRepository _lists;

    public PreviewAudienceHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        ITeachingGroupRepository groups,
        IContactRepository contacts,
        ICustomRecipientListRepository lists)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _groups = groups;
        _contacts = contacts;
        _lists = lists;
    }

    public async Task<Result<IReadOnlyList<CommunicationRecipientDto>>> HandleAsync(
        PreviewAudienceQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CommunicationRecipientDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewCommunicate(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CommunicationRecipientDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view Communicate.");
        }

        try
        {
            var resolved = await AudienceLoader.LoadAsync(
                query.AudienceType, query.AudienceKey, query.Channel,
                _pupils, _groups, _contacts, _lists, cancellationToken);
            var dtos = resolved
                .Select(r => new CommunicationRecipientDto(
                    r.ContactId,
                    r.PupilId,
                    r.GivenName,
                    r.FamilyName,
                    r.Address,
                    r.HasParentalResponsibility,
                    CommunicationRecipientStatuses.Pending,
                    r.Address is null ? "No address for this channel." : null))
                .ToList();
            return Result.Success<IReadOnlyList<CommunicationRecipientDto>>(dtos);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<IReadOnlyList<CommunicationRecipientDto>>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListCommunicationMessagesQuery;

public sealed class ListCommunicationMessagesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICommunicationMessageRepository _messages;
    private readonly IContactRepository _contacts;

    public ListCommunicationMessagesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICommunicationMessageRepository messages,
        IContactRepository contacts)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _messages = messages;
        _contacts = contacts;
    }

    public async Task<Result<IReadOnlyList<CommunicationMessageDto>>> HandleAsync(
        ListCommunicationMessagesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CommunicationMessageDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewCommunicate(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CommunicationMessageDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view Communicate.");
        }

        var messages = await _messages.ListAsync(cancellationToken);
        var contactIds = messages.SelectMany(m => m.Recipients.Select(r => r.ContactId)).Distinct().ToList();
        var contacts = (await _contacts.GetByIdsAsync(contactIds, cancellationToken)).ToDictionary(c => c.Id);
        var dtos = messages.Select(m => CommunicateMapper.ToDto(m, contacts)).ToList();
        return Result.Success<IReadOnlyList<CommunicationMessageDto>>(dtos);
    }
}

public sealed class SendCommunicationHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly ITeachingGroupRepository _groups;
    private readonly IContactRepository _contacts;
    private readonly ICustomRecipientListRepository _lists;
    private readonly ICommunicationMessageRepository _messages;
    private readonly ICommunicationDispatcher _dispatcher;
    private readonly IAuditWriter _audit;

    public SendCommunicationHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        ITeachingGroupRepository groups,
        IContactRepository contacts,
        ICustomRecipientListRepository lists,
        ICommunicationMessageRepository messages,
        ICommunicationDispatcher dispatcher,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _groups = groups;
        _contacts = contacts;
        _lists = lists;
        _messages = messages;
        _dispatcher = dispatcher;
        _audit = audit;
    }

    public async Task<Result<CommunicationMessageDto>> HandleAsync(
        SendCommunicationCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CommunicationMessageDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanSendCommunicate(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CommunicationMessageDto>(AppErrorCodes.Forbidden, "Not permitted to send messages.");
        }

        try
        {
            var resolved = await AudienceLoader.LoadAsync(
                command.AudienceType, command.AudienceKey, command.Channel,
                _pupils, _groups, _contacts, _lists, cancellationToken);
            if (resolved.Count == 0)
            {
                return Result.Failure<CommunicationMessageDto>(
                    AppErrorCodes.ValidationFailed, "No contacts match that MIS audience.");
            }

            var message = CommunicationMessage.Draft(
                command.Channel,
                command.Subject,
                command.Body,
                command.AudienceType,
                command.AudienceKey,
                _currentUser.UserId.Value);
            message.Queue(resolved
                .Select(r => new CommunicationRecipientDraft(r.ContactId, r.PupilId, r.Address))
                .ToList());

            foreach (var recipient in message.Recipients)
            {
                if (!recipient.HasAddress)
                {
                    recipient.MarkSkipped("No address for this channel.");
                    continue;
                }

                var dispatch = await _dispatcher.SendAsync(
                    message.Channel, recipient.Address, message.Subject, message.Body, cancellationToken);
                if (dispatch.Succeeded)
                {
                    recipient.MarkSent();
                }
                else
                {
                    recipient.MarkFailed(dispatch.Error ?? "Dispatch failed.");
                }
            }

            message.CompleteDispatch();
            await _messages.AddAsync(message, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "communicate.send",
                    "CommunicationMessage",
                    $"Sent {message.Channel} to {message.AudienceType} {message.AudienceKey}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    message.Id),
                cancellationToken);
            var contacts = (await _contacts.GetByIdsAsync(
                message.Recipients.Select(r => r.ContactId), cancellationToken)).ToDictionary(c => c.Id);
            return Result.Success(CommunicateMapper.ToDto(message, contacts));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CommunicationMessageDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<CommunicationMessageDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListCustomListsQuery;

public sealed class ListCustomListsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICustomRecipientListRepository _lists;

    public ListCustomListsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICustomRecipientListRepository lists)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _lists = lists;
    }

    public async Task<Result<IReadOnlyList<CustomRecipientListDto>>> HandleAsync(
        ListCustomListsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CustomRecipientListDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewCommunicate(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CustomRecipientListDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view Communicate.");
        }

        var lists = await _lists.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<CustomRecipientListDto>>(
            lists.Select(CommunicateMapper.ToDto).ToList());
    }
}

public sealed class CreateCustomListHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilRepository _pupils;
    private readonly ICustomRecipientListRepository _lists;
    private readonly IAuditWriter _audit;

    public CreateCustomListHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilRepository pupils,
        ICustomRecipientListRepository lists,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _pupils = pupils;
        _lists = lists;
        _audit = audit;
    }

    public async Task<Result<CustomRecipientListDto>> HandleAsync(
        CreateCustomListCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CommunicateAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CustomRecipientListDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanSendCommunicate(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CustomRecipientListDto>(AppErrorCodes.Forbidden, "Not permitted to create custom lists.");
        }

        try
        {
            var pupilIds = (command.PupilIds ?? []).Distinct().ToList();
            var pupils = await _pupils.ListByIdsAsync(pupilIds, cancellationToken);
            if (pupils.Count != pupilIds.Count)
            {
                return Result.Failure<CustomRecipientListDto>(
                    AppErrorCodes.ValidationFailed, "One or more pupils were not found.");
            }

            var list = CustomRecipientList.Create(command.Name, pupilIds, _currentUser.UserId.Value);
            await _lists.AddAsync(list, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "communicate.list",
                    "CustomRecipientList",
                    $"Created custom list {list.Name}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    list.Id),
                cancellationToken);
            return Result.Success(CommunicateMapper.ToDto(list));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CustomRecipientListDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

internal static class AudienceLoader
{
    public static async Task<IReadOnlyList<ResolvedCommunicationContact>> LoadAsync(
        string audienceType,
        string audienceKey,
        string channel,
        IPupilRepository pupils,
        ITeachingGroupRepository groups,
        IContactRepository contacts,
        ICustomRecipientListRepository lists,
        CancellationToken cancellationToken)
    {
        var pupilRows = await pupils.ListAsync(cancellationToken);
        var groupRows = await groups.ListAsync(cancellationToken);
        var type = CommunicationAudienceTypes.Normalise(audienceType);
        IReadOnlyList<GroupMembership> memberships = [];
        IReadOnlyList<Guid> customIds = [];
        if (type is CommunicationAudienceTypes.Class or CommunicationAudienceTypes.Cohort)
        {
            if (!Guid.TryParse(audienceKey, out var groupId))
            {
                throw new ArgumentException("Audience key must be a teaching group id.", nameof(audienceKey));
            }

            memberships = await groups.ListMembershipsAsync(groupId, cancellationToken);
        }
        else if (type == CommunicationAudienceTypes.Custom)
        {
            if (!Guid.TryParse(audienceKey, out var listId))
            {
                throw new ArgumentException("Audience key must be a custom list id.", nameof(audienceKey));
            }

            var list = await lists.GetByIdAsync(listId, cancellationToken)
                ?? throw new ArgumentException("Custom list was not found.", nameof(audienceKey));
            customIds = list.PupilIds;
        }

        var pupilIds = CommunicationAudienceResolver.ResolvePupilIds(
            type, audienceKey, pupilRows, groupRows, memberships, customIds);
        var links = (await contacts.ListPupilLinksAsync(cancellationToken))
            .Where(l => pupilIds.Contains(l.PupilId))
            .ToList();
        var contactRows = await contacts.GetByIdsAsync(links.Select(l => l.ContactId), cancellationToken);
        return CommunicationAudienceResolver.ResolveContacts(pupilIds, links, contactRows, channel);
    }
}

internal static class CommunicateMapper
{
    public static CommunicationMessageDto ToDto(
        CommunicationMessage message,
        IReadOnlyDictionary<Guid, Domain.People.Contact> contacts)
    {
        var recipients = message.Recipients.Select(r =>
        {
            contacts.TryGetValue(r.ContactId, out var contact);
            return new CommunicationRecipientDto(
                r.ContactId,
                r.PupilId,
                contact?.Name.GivenName ?? string.Empty,
                contact?.Name.FamilyName ?? string.Empty,
                string.IsNullOrEmpty(r.Address) ? null : r.Address,
                false,
                r.Status,
                r.Detail);
        }).ToList();
        return new CommunicationMessageDto(
            message.Id,
            message.Channel,
            message.Subject,
            message.Body,
            message.AudienceType,
            message.AudienceKey,
            message.Status,
            message.Recipients.Count,
            message.Recipients.Count(r => r.Status == CommunicationRecipientStatuses.Sent),
            message.Recipients.Count(r => r.Status == CommunicationRecipientStatuses.Skipped),
            message.CreatedAt,
            message.SentAt,
            recipients);
    }

    public static CustomRecipientListDto ToDto(CustomRecipientList list) =>
        new(list.Id, list.Name, list.PupilIds.Count, list.PupilIds);
}
