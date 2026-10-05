namespace SchoolsNet.Application.Auth;

public sealed record SessionDto(
    string SessionId,
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage,
    DateTimeOffset ExpiresAt);

public sealed record MeDto(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage);
