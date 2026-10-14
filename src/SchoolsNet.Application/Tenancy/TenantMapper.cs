using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public static class TenantMapper
{
    public static TenantDto ToDto(Tenant tenant) =>
        new(
            tenant.Id,
            tenant.Slug.Value,
            tenant.Name,
            tenant.DatabaseName,
            tenant.Phase.ToString(),
            tenant.Status.ToString(),
            tenant.DefaultLanguage,
            tenant.Urn,
            tenant.LaEstab,
            tenant.CountryId);
}
