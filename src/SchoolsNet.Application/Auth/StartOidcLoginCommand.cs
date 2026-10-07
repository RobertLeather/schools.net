using System.Security.Cryptography;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Identity;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Auth;

public sealed record StartOidcLoginCommand(Guid? IdpConfigId, string RedirectUri, string? ReturnPath);

public sealed class StartOidcLoginHandler
{
    public static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(10);

    private readonly ICurrentTenant _currentTenant;
    private readonly ISchoolUserRepository _users;
    private readonly IOidcProtocolClient _oidc;
    private readonly IOidcLoginStateStore _states;

    public StartOidcLoginHandler(
        ICurrentTenant currentTenant,
        ISchoolUserRepository users,
        IOidcProtocolClient oidc,
        IOidcLoginStateStore states)
    {
        _currentTenant = currentTenant;
        _users = users;
        _oidc = oidc;
        _states = states;
    }

    public async Task<Result<string>> HandleAsync(
        StartOidcLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved || _currentTenant.TenantId is null || string.IsNullOrWhiteSpace(_currentTenant.Slug))
        {
            return Result.Failure<string>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!Uri.TryCreate(command.RedirectUri, UriKind.Absolute, out var redirectUri)
            || (redirectUri.Scheme != Uri.UriSchemeHttps && redirectUri.Scheme != Uri.UriSchemeHttp))
        {
            return Result.Failure<string>(AppErrorCodes.ValidationFailed, "Redirect URI is invalid.");
        }

        var returnPath = NormaliseReturnPath(command.ReturnPath);
        var configs = await _users.ListIdpConfigsAsync(cancellationToken);
        var config = SelectConfig(configs, command.IdpConfigId);
        if (config is null)
        {
            return Result.Failure<string>(AppErrorCodes.OidcNotConfigured, "No enabled OIDC provider is configured.");
        }

        var state = CreateToken();
        var nonce = CreateToken();
        var codeVerifier = CreateToken();
        var codeChallenge = Sha256Base64Url(codeVerifier);

        await _states.SaveAsync(
            new OidcLoginState(
                state,
                _currentTenant.TenantId.Value,
                _currentTenant.Slug,
                config.Id,
                codeVerifier,
                nonce,
                redirectUri.ToString(),
                returnPath,
                DateTimeOffset.UtcNow.Add(StateLifetime)),
            StateLifetime,
            cancellationToken);

        return await _oidc.BuildAuthorizationUrlAsync(
            new OidcAuthorizationRequest(
                config.Authority!,
                config.BackchannelAuthority,
                config.ClientId!,
                redirectUri.ToString(),
                state,
                nonce,
                codeChallenge),
            cancellationToken);
    }

    public static string NormaliseReturnPath(string? returnPath)
    {
        if (string.IsNullOrWhiteSpace(returnPath))
        {
            return "/app";
        }

        var trimmed = returnPath.Trim();
        if (!trimmed.StartsWith('/') || trimmed.StartsWith("//") || trimmed.Contains('\\'))
        {
            return "/app";
        }

        return trimmed;
    }

    private static IdpConfig? SelectConfig(IReadOnlyList<IdpConfig> configs, Guid? idpConfigId)
    {
        var enabled = configs
            .Where(c => c.IsEnabled && c.ProviderType == IdpProviderType.Oidc && !string.IsNullOrWhiteSpace(c.Authority))
            .ToList();

        if (idpConfigId is Guid id)
        {
            return enabled.FirstOrDefault(c => c.Id == id);
        }

        return enabled.FirstOrDefault();
    }

    private static string CreateToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Base64Url(bytes);
    }

    internal static string Sha256Base64Url(string value)
    {
        var hash = SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(value));
        return Base64Url(hash);
    }

    private static string Base64Url(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
