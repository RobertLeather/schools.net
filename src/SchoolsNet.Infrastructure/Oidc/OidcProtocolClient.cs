using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.IdentityModel.Tokens;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;

namespace SchoolsNet.Infrastructure.Oidc;

public sealed class OidcProtocolClient : IOidcProtocolClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public OidcProtocolClient(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<Result<string>> BuildAuthorizationUrlAsync(
        OidcAuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var discovery = await GetDiscoveryAsync(request.Authority, request.BackchannelAuthority, cancellationToken);
        if (discovery is null || string.IsNullOrWhiteSpace(discovery.AuthorizationEndpoint))
        {
            return Result.Failure<string>(AppErrorCodes.OidcFailed, "OIDC discovery document is unavailable.");
        }

        var authorize = discovery.AuthorizationEndpoint.TrimEnd('/')
            + "?client_id=" + Uri.EscapeDataString(request.ClientId)
            + "&redirect_uri=" + Uri.EscapeDataString(request.RedirectUri)
            + "&response_type=code"
            + "&scope=" + Uri.EscapeDataString(request.Scope)
            + "&state=" + Uri.EscapeDataString(request.State)
            + "&nonce=" + Uri.EscapeDataString(request.Nonce)
            + "&code_challenge=" + Uri.EscapeDataString(request.CodeChallenge)
            + "&code_challenge_method=S256";

        if (!Uri.TryCreate(authorize, UriKind.Absolute, out _))
        {
            return Result.Failure<string>(AppErrorCodes.OidcFailed, "OIDC authorization endpoint is invalid.");
        }

        return Result.Success(authorize);
    }

    public async Task<Result<OidcUserClaims>> ExchangeAuthorizationCodeAsync(
        OidcCodeExchangeRequest request,
        CancellationToken cancellationToken = default)
    {
        var discovery = await GetDiscoveryAsync(request.Authority, request.BackchannelAuthority, cancellationToken);
        if (discovery is null
            || string.IsNullOrWhiteSpace(discovery.TokenEndpoint)
            || string.IsNullOrWhiteSpace(discovery.JwksUri))
        {
            return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC discovery document is unavailable.");
        }

        var tokenEndpoint = OidcUrlRewriter.RewriteToBackchannel(
            discovery.TokenEndpoint,
            request.Authority,
            request.BackchannelAuthority);

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = request.Code,
            ["redirect_uri"] = request.RedirectUri,
            ["client_id"] = request.ClientId,
            ["code_verifier"] = request.CodeVerifier
        };

        if (!string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            form["client_secret"] = request.ClientSecret;
        }

        using var tokenResponse = await _http.PostAsync(
            tokenEndpoint,
            new FormUrlEncodedContent(form),
            cancellationToken);

        if (!tokenResponse.IsSuccessStatusCode)
        {
            return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC token endpoint rejected the code.");
        }

        var tokens = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, cancellationToken);
        if (tokens is null || string.IsNullOrWhiteSpace(tokens.IdToken))
        {
            return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC token response did not include an id_token.");
        }

        var jwksUri = OidcUrlRewriter.RewriteToBackchannel(
            discovery.JwksUri,
            request.Authority,
            request.BackchannelAuthority);

        JsonWebKeySet jwks;
        try
        {
            var jwksJson = await _http.GetStringAsync(jwksUri, cancellationToken);
            jwks = new JsonWebKeySet(jwksJson);
        }
        catch (Exception)
        {
            return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC JWKS could not be loaded.");
        }

        var handler = new JwtSecurityTokenHandler();
        try
        {
            var principal = handler.ValidateToken(
                tokens.IdToken,
                new TokenValidationParameters
                {
                    ValidIssuer = request.Authority.TrimEnd('/'),
                    ValidAudience = request.ClientId,
                    IssuerSigningKeys = jwks.GetSigningKeys(),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ClockSkew = TimeSpan.FromMinutes(2)
                },
                out _);

            var nonce = principal.FindFirst("nonce")?.Value;
            if (!string.Equals(nonce, request.ExpectedNonce, StringComparison.Ordinal))
            {
                return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC nonce mismatch.");
            }

            var email = principal.FindFirst("email")?.Value
                ?? principal.FindFirst("preferred_username")?.Value
                ?? principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC token did not include an email claim.");
            }

            var name = principal.FindFirst("name")?.Value
                ?? principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value
                ?? email;
            var subject = principal.FindFirst("sub")?.Value
                ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? email;

            return Result.Success(new OidcUserClaims(subject, email.Trim().ToLowerInvariant(), name.Trim()));
        }
        catch (Exception)
        {
            return Result.Failure<OidcUserClaims>(AppErrorCodes.OidcFailed, "OIDC id_token validation failed.");
        }
    }

    private async Task<DiscoveryDocument?> GetDiscoveryAsync(
        string authority,
        string? backchannelAuthority,
        CancellationToken cancellationToken)
    {
        var source = string.IsNullOrWhiteSpace(backchannelAuthority) ? authority : backchannelAuthority;
        try
        {
            return await _http.GetFromJsonAsync<DiscoveryDocument>(
                OidcUrlRewriter.DiscoveryUrl(source),
                JsonOptions,
                cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private sealed class DiscoveryDocument
    {
        [JsonPropertyName("authorization_endpoint")]
        public string? AuthorizationEndpoint { get; set; }

        [JsonPropertyName("token_endpoint")]
        public string? TokenEndpoint { get; set; }

        [JsonPropertyName("jwks_uri")]
        public string? JwksUri { get; set; }
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("id_token")]
        public string? IdToken { get; set; }
    }
}
