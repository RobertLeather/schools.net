namespace SchoolsNet.Application.Common;

/// <summary>Stable, language-independent API error codes (I18N-04).</summary>
public static class AppErrorCodes
{
    public const string ValidationFailed = "validation.failed";
    public const string NotFound = "not_found";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string TenantNotResolved = "tenant.not_resolved";
    public const string TenantNotFound = "tenant.not_found";
    public const string TenantExists = "tenant.exists";
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string AccountLocked = "auth.account_locked";
    public const string SessionInvalid = "auth.session_invalid";
    public const string InviteInvalid = "auth.invite_invalid";
    public const string InviteExpired = "auth.invite_expired";
    public const string RateLimited = "auth.rate_limited";
    public const string OidcNotConfigured = "auth.oidc_not_configured";
    public const string OidcInvalidState = "auth.oidc_invalid_state";
    public const string OidcFailed = "auth.oidc_failed";
    public const string Conflict = "conflict";
}
