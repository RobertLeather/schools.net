using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record SessionDto(
    string SessionId,
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage,
    DateTimeOffset ExpiresAt,
    string PreferredTheme = "light")
{
    public static SessionDto From(SessionRecord session, string? preferredTheme = null) =>
        new(
            session.SessionId,
            session.UserId,
            session.Email,
            session.DisplayName,
            session.Roles,
            session.PreferredLanguage,
            session.ExpiresAt,
            UiThemes.Normalise(preferredTheme));
}

public sealed record MeDto(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string PreferredLanguage,
    string PreferredTheme = "light");
