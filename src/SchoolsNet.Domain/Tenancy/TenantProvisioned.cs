using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Tenancy;

public sealed record TenantProvisioned(Guid TenantId, string Slug, string DatabaseName) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
