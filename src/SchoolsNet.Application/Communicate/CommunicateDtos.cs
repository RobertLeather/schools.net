namespace SchoolsNet.Application.Communicate;

public sealed record AudienceOptionDto(string Key, string Label, int PupilCount);

public sealed record CommunicationAudiencesDto(
    IReadOnlyList<AudienceOptionDto> Years,
    IReadOnlyList<AudienceOptionDto> Classes,
    IReadOnlyList<AudienceOptionDto> Cohorts,
    IReadOnlyList<AudienceOptionDto> CustomLists);

public sealed record CommunicationRecipientDto(
    Guid ContactId,
    Guid PupilId,
    string GivenName,
    string FamilyName,
    string? Address,
    bool HasParentalResponsibility,
    string Status,
    string? Detail);

public sealed record CommunicationMessageDto(
    Guid Id,
    string Channel,
    string Subject,
    string Body,
    string AudienceType,
    string AudienceKey,
    string Status,
    int RecipientCount,
    int SentCount,
    int SkippedCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SentAt,
    IReadOnlyList<CommunicationRecipientDto> Recipients);

public sealed record CustomRecipientListDto(
    Guid Id,
    string Name,
    int PupilCount,
    IReadOnlyList<Guid> PupilIds);

public sealed record PreviewAudienceQuery(string AudienceType, string AudienceKey, string Channel);

public sealed record SendCommunicationCommand(
    string Channel,
    string Subject,
    string Body,
    string AudienceType,
    string AudienceKey);

public sealed record CreateCustomListCommand(string Name, IReadOnlyList<Guid> PupilIds);
