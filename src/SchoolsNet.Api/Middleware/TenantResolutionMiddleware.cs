using SchoolsNet.Api.Http;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Infrastructure.Context;

namespace SchoolsNet.Api.Middleware;

public sealed class TenantResolutionMiddleware
{
    private static readonly HashSet<string> ReservedSubdomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "www", "api", "app", "localhost", "health", "ready"
    };

    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(
        HttpContext context,
        TenantContext tenantContext,
        ITenantRepository tenants)
    {
        var slugText = ResolveSlug(context);
        if (!string.IsNullOrWhiteSpace(slugText))
        {
            try
            {
                var slug = TenantSlug.Create(slugText);
                var tenant = await tenants.GetBySlugAsync(slug, context.RequestAborted);
                if (tenant is not null && !tenant.IsDeleted)
                {
                    tenantContext.TenantId = tenant.Id;
                    tenantContext.Slug = tenant.Slug.Value;
                    tenantContext.DatabaseName = tenant.DatabaseName;
                    tenantContext.MatId = tenant.MatId;
                    tenantContext.CountryId = tenant.CountryId;
                    tenantContext.DefaultLanguage = tenant.DefaultLanguage;
                }
            }
            catch (ArgumentException)
            {
                // Invalid slug format — leave tenant unresolved.
            }
        }

        await _next(context);
    }

    private static string? ResolveSlug(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(ApiResults.TenantSlugHeaderName, out var headerValues))
        {
            var header = headerValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header.Trim();
            }
        }

        var queryTenant = context.Request.Query["tenant"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(queryTenant))
        {
            return queryTenant.Trim();
        }

        var pathSlug = TryPathSlug(context.Request);
        if (!string.IsNullOrWhiteSpace(pathSlug))
        {
            return pathSlug;
        }

        return TryHostSlug(context.Request.Host.Host);
    }

    private static string? TryPathSlug(HttpRequest request)
    {
        var path = request.Path.Value;
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        // /t/{slug}/...
        const string prefix = "/t/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var remainder = path[prefix.Length..];
        var slash = remainder.IndexOf('/');
        var slug = slash < 0 ? remainder : remainder[..slash];
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var rest = slash < 0 ? string.Empty : remainder[slash..];
        request.Path = string.IsNullOrEmpty(rest) ? "/" : rest;
        return slug;
    }

    private static string? TryHostSlug(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        // Strip port already handled by HostString.Host
        var parts = host.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return null;
        }

        // localhost subdomains: {slug}.localhost
        if (parts.Length == 2
            && parts[1].Equals("localhost", StringComparison.OrdinalIgnoreCase)
            && !ReservedSubdomains.Contains(parts[0]))
        {
            return parts[0];
        }

        // {slug}.example.com (at least three labels)
        if (parts.Length >= 3 && !ReservedSubdomains.Contains(parts[0]))
        {
            return parts[0];
        }

        return null;
    }
}
