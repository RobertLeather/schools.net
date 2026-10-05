namespace SchoolsNet.Domain.Ports;

public sealed record SessionRecord(
    string SessionId,
    Guid UserId,
    Guid TenantId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage,
    DateTimeOffset ExpiresAt);
