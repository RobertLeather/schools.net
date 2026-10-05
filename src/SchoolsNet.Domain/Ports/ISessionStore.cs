namespace SchoolsNet.Domain.Ports;

public interface ISessionStore
{
    Task<SessionRecord> CreateAsync(
        Guid userId,
        Guid tenantId,
        string email,
        string displayName,
        IReadOnlyList<string> roles,
        string preferredLanguage,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);

    Task<SessionRecord?> GetAsync(string sessionId, CancellationToken cancellationToken = default);

    Task RevokeAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<SessionRecord?> RefreshAsync(
        string sessionId,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default);
}
