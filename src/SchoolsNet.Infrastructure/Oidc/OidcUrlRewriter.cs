namespace SchoolsNet.Infrastructure.Oidc;

/// <summary>
/// Maps browser-facing OIDC URLs onto the API's back-channel authority
/// (container DNS vs published localhost port).
/// </summary>
public static class OidcUrlRewriter
{
    public static string RewriteToBackchannel(string url, string publicAuthority, string? backchannelAuthority)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return url;
        }

        if (string.IsNullOrWhiteSpace(backchannelAuthority))
        {
            return url;
        }

        var publicBase = publicAuthority.Trim().TrimEnd('/');
        var backBase = backchannelAuthority.Trim().TrimEnd('/');
        if (string.Equals(publicBase, backBase, StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        if (url.StartsWith(publicBase, StringComparison.OrdinalIgnoreCase))
        {
            return backBase + url[publicBase.Length..];
        }

        return url;
    }

    public static string DiscoveryUrl(string authority) =>
        $"{authority.Trim().TrimEnd('/')}/.well-known/openid-configuration";
}
