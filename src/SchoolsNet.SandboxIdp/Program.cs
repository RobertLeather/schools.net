using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<SandboxIdpOptions>(builder.Configuration.GetSection(SandboxIdpOptions.SectionName));
builder.Services.AddSingleton<SigningCredentialsHolder>();
builder.Services.AddSingleton<AuthorizationCodeStore>();

var app = builder.Build();
var options = app.Configuration.GetSection(SandboxIdpOptions.SectionName).Get<SandboxIdpOptions>()
    ?? new SandboxIdpOptions();

app.MapGet("/healthz", () => Results.Ok(new { status = "live" }));

app.MapGet("/.well-known/openid-configuration", () =>
{
    var issuer = options.Issuer.TrimEnd('/');
    return Results.Json(new
    {
        issuer,
        authorization_endpoint = $"{issuer}/authorize",
        token_endpoint = $"{issuer}/token",
        jwks_uri = $"{issuer}/jwks",
        response_types_supported = new[] { "code" },
        subject_types_supported = new[] { "public" },
        id_token_signing_alg_values_supported = new[] { "RS256" },
        scopes_supported = new[] { "openid", "profile", "email" },
        token_endpoint_auth_methods_supported = new[] { "none", "client_secret_post" },
        code_challenge_methods_supported = new[] { "S256" }
    });
});

app.MapGet("/jwks", (SigningCredentialsHolder signing) => Results.Json(signing.Jwks));

app.MapGet("/authorize", (HttpRequest request) =>
{
    var values = ReadQuery(request.Query);
    var error = ValidateAuthorize(values, options, out var authorize);
    if (error is not null || authorize is null)
    {
        return Results.Text(error ?? "Invalid request.", "text/plain", statusCode: StatusCodes.Status400BadRequest);
    }

    return Results.Content(LoginHtml(authorize, errorMessage: null), "text/html; charset=utf-8");
});

app.MapPost("/authorize", async (HttpRequest request, AuthorizationCodeStore codes) =>
{
    var form = await request.ReadFormAsync();
    var values = ReadForm(form);
    var error = ValidateAuthorize(values, options, out var authorize);
    if (error is not null || authorize is null)
    {
        return Results.Text(error ?? "Invalid request.", "text/plain", statusCode: StatusCodes.Status400BadRequest);
    }

    var email = (values.GetValueOrDefault("email") ?? string.Empty).Trim().ToLowerInvariant();
    var password = values.GetValueOrDefault("password") ?? string.Empty;
    var user = options.Users.FirstOrDefault(u =>
        string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)
        && u.Password == password);

    if (user is null)
    {
        return Results.Content(LoginHtml(authorize, "Invalid email or password."), "text/html; charset=utf-8");
    }

    var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    codes.Save(new IssuedAuthorizationCode(
        code,
        authorize.ClientId,
        authorize.RedirectUri,
        authorize.Nonce,
        authorize.CodeChallenge,
        user.Email,
        user.Name,
        DateTimeOffset.UtcNow.AddMinutes(5)));

    var separator = authorize.RedirectUri.Contains('?', StringComparison.Ordinal) ? "&" : "?";
    var location = authorize.RedirectUri
        + separator
        + "code=" + Uri.EscapeDataString(code)
        + "&state=" + Uri.EscapeDataString(authorize.State ?? string.Empty);

    return Results.Redirect(location);
});

app.MapPost("/token", async (
    HttpRequest request,
    AuthorizationCodeStore codes,
    SigningCredentialsHolder signing) =>
{
    var form = await request.ReadFormAsync();
    if (!string.Equals(form["grant_type"], "authorization_code", StringComparison.Ordinal))
    {
        return Results.Json(new { error = "unsupported_grant_type" }, statusCode: StatusCodes.Status400BadRequest);
    }

    var clientId = form["client_id"].ToString();
    var redirectUri = form["redirect_uri"].ToString();
    var code = form["code"].ToString();
    var verifier = form["code_verifier"].ToString();

    if (!string.Equals(clientId, options.ClientId, StringComparison.Ordinal))
    {
        return Results.Json(new { error = "invalid_client" }, statusCode: StatusCodes.Status400BadRequest);
    }

    var issued = codes.Take(code);
    if (issued is null
        || issued.ExpiresAt <= DateTimeOffset.UtcNow
        || !string.Equals(issued.RedirectUri, redirectUri, StringComparison.Ordinal)
        || !string.Equals(issued.ClientId, clientId, StringComparison.Ordinal)
        || !VerifyPkce(verifier, issued.CodeChallenge))
    {
        return Results.Json(new { error = "invalid_grant" }, statusCode: StatusCodes.Status400BadRequest);
    }

    var now = DateTimeOffset.UtcNow;
    var token = new JwtSecurityToken(
        issuer: options.Issuer.TrimEnd('/'),
        audience: options.ClientId,
        claims:
        [
            new Claim("sub", issued.Email),
            new Claim("email", issued.Email),
            new Claim("email_verified", "true"),
            new Claim("name", issued.Name),
            new Claim("preferred_username", issued.Email),
            new Claim("nonce", issued.Nonce)
        ],
        notBefore: now.UtcDateTime,
        expires: now.AddMinutes(10).UtcDateTime,
        signingCredentials: signing.Credentials);

    var idToken = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Json(new
    {
        access_token = idToken,
        id_token = idToken,
        token_type = "Bearer",
        expires_in = 600
    });
});

app.Run();

static Dictionary<string, string> ReadQuery(IQueryCollection query)
{
    var values = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var pair in query)
    {
        values[pair.Key] = pair.Value.ToString();
    }

    return values;
}

static Dictionary<string, string> ReadForm(IFormCollection form)
{
    var values = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var pair in form)
    {
        values[pair.Key] = pair.Value.ToString();
    }

    return values;
}

static string? ValidateAuthorize(
    IReadOnlyDictionary<string, string> values,
    SandboxIdpOptions options,
    out AuthorizeRequest? authorize)
{
    authorize = null;
    var clientId = values.GetValueOrDefault("client_id") ?? string.Empty;
    var redirectUri = values.GetValueOrDefault("redirect_uri") ?? string.Empty;
    var responseType = values.GetValueOrDefault("response_type") ?? string.Empty;
    var state = values.GetValueOrDefault("state");
    var nonce = values.GetValueOrDefault("nonce") ?? string.Empty;
    var challenge = values.GetValueOrDefault("code_challenge") ?? string.Empty;
    var method = values.GetValueOrDefault("code_challenge_method") ?? string.Empty;

    if (!string.Equals(clientId, options.ClientId, StringComparison.Ordinal))
    {
        return "Unknown client_id.";
    }

    if (!options.RedirectUris.Contains(redirectUri, StringComparer.Ordinal))
    {
        return "redirect_uri is not registered.";
    }

    if (!string.Equals(responseType, "code", StringComparison.Ordinal))
    {
        return "response_type must be code.";
    }

    if (!string.Equals(method, "S256", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(challenge))
    {
        return "PKCE S256 is required.";
    }

    if (string.IsNullOrWhiteSpace(nonce))
    {
        return "nonce is required.";
    }

    authorize = new AuthorizeRequest(clientId, redirectUri, state, nonce, challenge);
    return null;
}

static bool VerifyPkce(string verifier, string challenge)
{
    if (string.IsNullOrWhiteSpace(verifier) || string.IsNullOrWhiteSpace(challenge))
    {
        return false;
    }

    var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
    var computed = Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    return CryptographicOperations.FixedTimeEquals(
        Encoding.ASCII.GetBytes(computed),
        Encoding.ASCII.GetBytes(challenge));
}

static string LoginHtml(AuthorizeRequest authorize, string? errorMessage)
{
    var errorHtml = string.IsNullOrWhiteSpace(errorMessage)
        ? string.Empty
        : $"<p role=\"alert\" style=\"color:#8b0000\">{System.Net.WebUtility.HtmlEncode(errorMessage)}</p>";

    return $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <title>Sandbox IdP — schools.net</title>
          <style>
            body { font-family: system-ui, sans-serif; margin: 2rem auto; max-width: 28rem; color: #1b1b1b; background: #fff; }
            label { display: flex; flex-direction: column; gap: 0.35rem; font-weight: 600; margin-bottom: 1rem; }
            input, button { min-height: 2.75rem; font: inherit; padding: 0.35rem 0.6rem; }
            button { font-weight: 600; }
            .muted { color: #3c4043; }
            code { font-size: 0.95em; }
          </style>
        </head>
        <body>
          <h1>schools.net sandbox IdP</h1>
          <p class="muted">Demo SSO for Phase 0. Use a seeded school admin email and password <code>Passw0rd!</code>.</p>
          {{errorHtml}}
          <form method="post" action="/authorize">
            <input type="hidden" name="client_id" value="{{System.Net.WebUtility.HtmlEncode(authorize.ClientId)}}" />
            <input type="hidden" name="redirect_uri" value="{{System.Net.WebUtility.HtmlEncode(authorize.RedirectUri)}}" />
            <input type="hidden" name="response_type" value="code" />
            <input type="hidden" name="scope" value="openid profile email" />
            <input type="hidden" name="state" value="{{System.Net.WebUtility.HtmlEncode(authorize.State ?? string.Empty)}}" />
            <input type="hidden" name="nonce" value="{{System.Net.WebUtility.HtmlEncode(authorize.Nonce)}}" />
            <input type="hidden" name="code_challenge" value="{{System.Net.WebUtility.HtmlEncode(authorize.CodeChallenge)}}" />
            <input type="hidden" name="code_challenge_method" value="S256" />
            <label>Email
              <input type="email" name="email" autocomplete="username" required />
            </label>
            <label>Password
              <input type="password" name="password" autocomplete="current-password" required />
            </label>
            <button type="submit">Continue</button>
          </form>
        </body>
        </html>
        """;
}

internal sealed class SandboxIdpOptions
{
    public const string SectionName = "SandboxIdp";

    public string Issuer { get; set; } = "http://localhost:8082";

    public string ClientId { get; set; } = "schoolsnet-dev";

    public List<string> RedirectUris { get; set; } = ["http://localhost:8080/api/v1/auth/oidc/callback"];

    public List<SandboxUser> Users { get; set; } = [];
}

internal sealed class SandboxUser
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}

internal sealed record AuthorizeRequest(
    string ClientId,
    string RedirectUri,
    string? State,
    string Nonce,
    string CodeChallenge);

internal sealed record IssuedAuthorizationCode(
    string Code,
    string ClientId,
    string RedirectUri,
    string Nonce,
    string CodeChallenge,
    string Email,
    string Name,
    DateTimeOffset ExpiresAt);

internal sealed class AuthorizationCodeStore
{
    private readonly ConcurrentDictionary<string, IssuedAuthorizationCode> _codes = new(StringComparer.Ordinal);

    public void Save(IssuedAuthorizationCode issued) => _codes[issued.Code] = issued;

    public IssuedAuthorizationCode? Take(string code)
    {
        _codes.TryRemove(code, out var issued);
        return issued;
    }
}

internal sealed class SigningCredentialsHolder
{
    public SigningCredentialsHolder()
    {
        var rsa = RSA.Create(2048);
        var privateKey = new RsaSecurityKey(rsa) { KeyId = "sandbox-idp" };
        Credentials = new SigningCredentials(privateKey, SecurityAlgorithms.RsaSha256);

        var publicRsa = RSA.Create();
        publicRsa.ImportParameters(rsa.ExportParameters(includePrivateParameters: false));
        var publicKey = new RsaSecurityKey(publicRsa) { KeyId = "sandbox-idp" };
        var jwk = JsonWebKeyConverter.ConvertFromRSASecurityKey(publicKey);
        Jwks = new { keys = new[] { jwk } };
    }

    public SigningCredentials Credentials { get; }

    public object Jwks { get; }
}
