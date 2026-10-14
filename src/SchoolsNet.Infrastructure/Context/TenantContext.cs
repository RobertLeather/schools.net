using SchoolsNet.Application.Abstractions;

namespace SchoolsNet.Infrastructure.Context;

/// <summary>
/// Scoped tenant ambient state; set by API middleware after slug resolution.
/// </summary>
public sealed class TenantContext : ICurrentTenant
{
    public Guid? TenantId { get; set; }

    public string? Slug { get; set; }

    public string? DatabaseName { get; set; }

    public Guid? MatId { get; set; }

    public Guid? CountryId { get; set; }

    public string DefaultLanguage { get; set; } = "en";

    public bool IsResolved =>
        TenantId.HasValue
        && !string.IsNullOrWhiteSpace(Slug)
        && !string.IsNullOrWhiteSpace(DatabaseName);
}
