using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Communicate;

/// <summary>COM-02: resolve MIS year, class, cohort, or custom-list audiences to contacts.</summary>
public static class CommunicationAudienceResolver
{
    public static IReadOnlyList<Guid> ResolvePupilIds(
        string audienceType,
        string audienceKey,
        IReadOnlyList<Pupil> pupils,
        IReadOnlyList<TeachingGroup> groups,
        IReadOnlyList<GroupMembership> memberships,
        IReadOnlyList<Guid> customPupilIds)
    {
        ArgumentNullException.ThrowIfNull(pupils);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(memberships);
        ArgumentNullException.ThrowIfNull(customPupilIds);

        var type = CommunicationAudienceTypes.Normalise(audienceType);
        if (!CommunicationAudienceTypes.IsValid(type))
        {
            throw new ArgumentException("Audience type is not recognised.", nameof(audienceType));
        }

        if (string.IsNullOrWhiteSpace(audienceKey))
        {
            throw new ArgumentException("Audience key is required.", nameof(audienceKey));
        }

        var key = audienceKey.Trim();
        return type switch
        {
            CommunicationAudienceTypes.Year => pupils
                .Where(p => string.Equals(p.YearGroup, key, StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Id)
                .Distinct()
                .ToList(),
            CommunicationAudienceTypes.Class => MembersOf(key, groups, memberships, GroupTypes.Teaching, GroupTypes.Registration),
            CommunicationAudienceTypes.Cohort => MembersOf(key, groups, memberships, GroupTypes.Year),
            CommunicationAudienceTypes.Custom => customPupilIds.Where(id => id != Guid.Empty).Distinct().ToList(),
            _ => []
        };
    }

    public static IReadOnlyList<ResolvedCommunicationContact> ResolveContacts(
        IReadOnlyList<Guid> pupilIds,
        IReadOnlyList<PupilContactLink> links,
        IReadOnlyList<Contact> contacts,
        string channel)
    {
        ArgumentNullException.ThrowIfNull(pupilIds);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(contacts);

        var normalisedChannel = CommunicationChannels.Normalise(channel);
        var pupilSet = pupilIds.ToHashSet();
        var contactById = contacts.ToDictionary(c => c.Id);
        var resolved = new List<ResolvedCommunicationContact>();
        var seen = new HashSet<(Guid ContactId, Guid PupilId)>();

        foreach (var link in links
                     .Where(l => pupilSet.Contains(l.PupilId))
                     .OrderBy(l => l.PupilId)
                     .ThenByDescending(l => l.HasParentalResponsibility)
                     .ThenBy(l => l.Priority))
        {
            if (!contactById.TryGetValue(link.ContactId, out var contact))
            {
                continue;
            }

            if (!seen.Add((link.ContactId, link.PupilId)))
            {
                continue;
            }

            var address = normalisedChannel == CommunicationChannels.Sms ? contact.Phone : contact.Email;
            resolved.Add(new ResolvedCommunicationContact(
                contact.Id,
                link.PupilId,
                contact.Name.GivenName,
                contact.Name.FamilyName,
                address,
                link.HasParentalResponsibility));
        }

        return resolved;
    }

    private static IReadOnlyList<Guid> MembersOf(
        string audienceKey,
        IReadOnlyList<TeachingGroup> groups,
        IReadOnlyList<GroupMembership> memberships,
        params string[] allowedTypes)
    {
        if (!Guid.TryParse(audienceKey, out var groupId))
        {
            throw new ArgumentException("Audience key must be a teaching group id.", nameof(audienceKey));
        }

        var group = groups.FirstOrDefault(g => g.Id == groupId);
        if (group is null)
        {
            throw new ArgumentException("Teaching group was not found.", nameof(audienceKey));
        }

        if (!allowedTypes.Contains(group.GroupType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Teaching group is not valid for this audience type.", nameof(audienceKey));
        }

        return memberships
            .Where(m => m.TeachingGroupId == groupId)
            .Select(m => m.PupilId)
            .Distinct()
            .ToList();
    }
}

public sealed record ResolvedCommunicationContact(
    Guid ContactId,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? Address,
    bool HasParentalResponsibility);
