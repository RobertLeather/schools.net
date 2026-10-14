using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed record ProvisionTenantCommand(
    string Slug,
    string Name,
    SchoolPhase Phase,
    string? Urn = null,
    string? LaEstab = null,
    string DefaultLanguage = "en",
    Guid? MatId = null,
    Guid? CountryId = null);

public sealed record TenantDto(
    Guid Id,
    string Slug,
    string Name,
    string DatabaseName,
    string Phase,
    string Status,
    string DefaultLanguage,
    string? Urn,
    string? LaEstab,
    Guid? CountryId);
