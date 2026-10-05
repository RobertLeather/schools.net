using System.Security.Cryptography;
using System.Text.Json;
using SchoolsNet.Domain.Ports;
using StackExchange.Redis;

namespace SchoolsNet.Infrastructure.Redis;

public sealed class RedisSessionStore : ISessionStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _redis;

    public RedisSessionStore(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<SessionRecord> CreateAsync(
        Guid userId,
        Guid tenantId,
        string email,
        string displayName,
        IReadOnlyList<string> roles,
        string preferredLanguage,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        var sessionId = GenerateSessionId();
        var record = new SessionRecord(
            sessionId,
            userId,
            tenantId,
            email,
            displayName,
            roles.ToArray(),
            preferredLanguage,
            DateTimeOffset.UtcNow.Add(lifetime));

        var db = _redis.GetDatabase();
        var payload = JsonSerializer.Serialize(record, JsonOptions);
        await db.StringSetAsync(Key(sessionId), payload, lifetime);
        return record;
    }

    public async Task<SessionRecord?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        var db = _redis.GetDatabase();
        var value = await db.StringGetAsync(Key(sessionId));
        if (value.IsNullOrEmpty)
        {
            return null;
        }

        return JsonSerializer.Deserialize<SessionRecord>((string)value!, JsonOptions);
    }

    public async Task RevokeAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        var db = _redis.GetDatabase();
        await db.KeyDeleteAsync(Key(sessionId));
    }

    public async Task<SessionRecord?> RefreshAsync(
        string sessionId,
        TimeSpan lifetime,
        CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync(sessionId, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        var refreshed = existing with { ExpiresAt = DateTimeOffset.UtcNow.Add(lifetime) };
        var db = _redis.GetDatabase();
        var payload = JsonSerializer.Serialize(refreshed, JsonOptions);
        await db.StringSetAsync(Key(sessionId), payload, lifetime);
        return refreshed;
    }

    private static string Key(string sessionId) => $"session:{sessionId}";

    private static string GenerateSessionId()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
