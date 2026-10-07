using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record SessionDto(
    string SessionId,
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage,
    DateTimeOffset ExpiresAt)
{
    public static SessionDto From(SessionRecord session) =>
        new(
            session.SessionId,
            session.UserId,
            session.Email,
            session.DisplayName,
            session.Roles,
            session.PreferredLanguage,
            session.ExpiresAt);
}

public sealed record MeDto(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage);
