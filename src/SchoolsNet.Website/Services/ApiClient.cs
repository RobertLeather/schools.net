using System.Net.Http.Json;
using System.Text.Json;

namespace SchoolsNet.Website.Services;

public sealed class ApiClient
{
    private readonly HttpClient _http;
    private readonly SessionState _session;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ApiClient(HttpClient http, SessionState session)
    {
        _http = http;
        _session = session;
    }

    public async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, path);
        return await SendAsync<T>(request, cancellationToken);
    }

    public async Task<ApiResult<T>> PostAsync<T>(string path, object body, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Post, path);
        request.Content = JsonContent.Create(body);
        return await SendAsync<T>(request, cancellationToken);
    }

    public async Task<ApiResult<T>> PutAsync<T>(string path, object body, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Put, path);
        request.Content = JsonContent.Create(body);
        return await SendAsync<T>(request, cancellationToken);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        if (!string.IsNullOrEmpty(_session.SessionId))
        {
            request.Headers.TryAddWithoutValidation("X-Session-Id", _session.SessionId);
        }

        if (!string.IsNullOrEmpty(_session.TenantSlug))
        {
            request.Headers.TryAddWithoutValidation("X-Tenant-Slug", _session.TenantSlug);
        }

        if (!string.IsNullOrEmpty(_session.Language))
        {
            request.Headers.TryAddWithoutValidation("Accept-Language", _session.Language);
        }

        return request;
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = TryParseError(payload);
                return ApiResult<T>.Fail(error?.Code ?? "http.error", error?.Message ?? response.ReasonPhrase ?? "Request failed");
            }

            if (string.IsNullOrWhiteSpace(payload))
            {
                return ApiResult<T>.Ok(default!);
            }

            var value = JsonSerializer.Deserialize<T>(payload, JsonOptions);
            return ApiResult<T>.Ok(value!);
        }
        catch (Exception ex)
        {
            return ApiResult<T>.Fail("http.exception", ex.Message);
        }
    }

    private static ApiErrorBody? TryParseError(string payload)
    {
        try
        {
            var wrapper = JsonSerializer.Deserialize<ApiErrorWrapper>(payload, JsonOptions);
            return wrapper?.Error;
        }
        catch
        {
            return null;
        }
    }

    private sealed record ApiErrorWrapper(ApiErrorBody? Error);
    private sealed record ApiErrorBody(string? Code, string? Message);
}

public sealed class ApiResult<T>
{
    public bool Succeeded { get; init; }
    public T? Value { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static ApiResult<T> Ok(T value) => new() { Succeeded = true, Value = value };
    public static ApiResult<T> Fail(string code, string message) =>
        new() { Succeeded = false, ErrorCode = code, ErrorMessage = message };
}
