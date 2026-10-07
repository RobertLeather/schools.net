namespace SchoolsNet.Application.Abstractions;

public sealed record OidcLoginState(
    string State,
    Guid TenantId,
    string TenantSlug,
    Guid IdpConfigId,
    string CodeVerifier,
    string Nonce,
    string RedirectUri,
    string ReturnPath,
    DateTimeOffset ExpiresAt);

public interface IOidcLoginStateStore
{
    Task SaveAsync(OidcLoginState state, TimeSpan lifetime, CancellationToken cancellationToken = default);

    Task<OidcLoginState?> GetAsync(string state, CancellationToken cancellationToken = default);

    Task<OidcLoginState?> TakeAsync(string state, CancellationToken cancellationToken = default);
}
