using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Infrastructure.Options;

namespace SchoolsNet.Infrastructure.Transfers;

/// <summary>XFR-03: posts a CTF artefact to the configured S2S endpoint using secret credentials.</summary>
public sealed class HttpS2SClient : IS2SClient
{
    private readonly HttpClient _http;
    private readonly S2SOptions _options;

    public HttpS2SClient(HttpClient http, IOptions<SchoolsNetOptions> options)
    {
        _http = http;
        _options = options.Value.S2S;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Endpoint);

    public string Endpoint => _options.Endpoint?.Trim() ?? string.Empty;

    public async Task<S2SSendResult> SendAsync(string xml, string fileName, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
        {
            return new S2SSendResult(false, null, "S2S endpoint is not configured.", string.Empty);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(xml, Encoding.UTF8, "application/xml")
        };
        request.Headers.TryAddWithoutValidation("X-File-Name", fileName);
        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            var token = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{_options.Username}:{_options.Password ?? string.Empty}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
        }

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var summary = response.IsSuccessStatusCode
                ? $"S2S accepted {fileName} with HTTP {(int)response.StatusCode}."
                : $"S2S rejected {fileName} with HTTP {(int)response.StatusCode}: {Trim(body)}";
            return new S2SSendResult(response.IsSuccessStatusCode, (int)response.StatusCode, summary, Endpoint);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new S2SSendResult(false, null, $"S2S transport failed: {ex.Message}", Endpoint);
        }
    }

    private static string Trim(string value) =>
        value.Length <= 200 ? value : value[..200];
}
