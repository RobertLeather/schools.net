namespace SchoolsNet.Website.Services;

public static class OidcStartUrl
{
    /// <summary>
    /// Browser-facing API origin. Server-side <c>Api:BaseUrl</c> may be an in-network
    /// host such as <c>http://api:8080</c> that the user's browser cannot reach.
    /// </summary>
    public static string ResolveBrowserApiBase(string? publicBaseUrl, string? baseUrl)
    {
        if (!string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            return publicBaseUrl.Trim().TrimEnd('/');
        }

        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            return baseUrl.Trim().TrimEnd('/');
        }

        return "http://localhost:8080";
    }

    public static string Build(string apiBaseUrl, Guid idpId, string tenantSlug, string returnPath = "/mis")
    {
        var baseUrl = (apiBaseUrl ?? string.Empty).TrimEnd('/');
        var tenant = Uri.EscapeDataString(tenantSlug.Trim());
        var path = Uri.EscapeDataString(string.IsNullOrWhiteSpace(returnPath) ? "/mis" : returnPath);
        return $"{baseUrl}/api/v1/auth/oidc/start?idpId={idpId:D}&tenant={tenant}&returnPath={path}";
    }
}
