using SchoolsNet.Application.Common;

namespace SchoolsNet.Application.Abstractions;

public sealed record OidcAuthorizationRequest(
    string Authority,
    string? BackchannelAuthority,
    string ClientId,
    string RedirectUri,
    string State,
    string Nonce,
    string CodeChallenge,
    string Scope = "openid profile email");

public sealed record OidcCodeExchangeRequest(
    string Authority,
    string? BackchannelAuthority,
    string ClientId,
    string? ClientSecret,
    string RedirectUri,
    string Code,
    string CodeVerifier,
    string ExpectedNonce);

public sealed record OidcUserClaims(string Subject, string Email, string DisplayName);

public interface IOidcProtocolClient
{
    Task<Result<string>> BuildAuthorizationUrlAsync(
        OidcAuthorizationRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<OidcUserClaims>> ExchangeAuthorizationCodeAsync(
        OidcCodeExchangeRequest request,
        CancellationToken cancellationToken = default);
}
