using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using StackExchange.Redis;

namespace SchoolsNet.Infrastructure.Redis;

public sealed class RedisOidcLoginStateStore : IOidcLoginStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _redis;

    public RedisOidcLoginStateStore(IConnectionMultiplexer redis) => _redis = redis;

    public async Task SaveAsync(OidcLoginState state, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var db = _redis.GetDatabase();
        var payload = JsonSerializer.Serialize(state, JsonOptions);
        await db.StringSetAsync(Key(state.State), payload, lifetime);
    }

    public async Task<OidcLoginState?> GetAsync(string state, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var db = _redis.GetDatabase();
        var value = await db.StringGetAsync(Key(state));
        if (value.IsNullOrEmpty)
        {
            return null;
        }

        return JsonSerializer.Deserialize<OidcLoginState>((string)value!, JsonOptions);
    }

    public async Task<OidcLoginState?> TakeAsync(string state, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            return null;
        }

        var db = _redis.GetDatabase();
        var key = Key(state);
        var value = await db.StringGetAsync(key);
        if (value.IsNullOrEmpty)
        {
            return null;
        }

        await db.KeyDeleteAsync(key);
        return JsonSerializer.Deserialize<OidcLoginState>((string)value!, JsonOptions);
    }

    private static string Key(string state) => $"oidc:state:{state}";
}
