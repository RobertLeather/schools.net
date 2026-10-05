using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Identity;

/// <summary>
/// Per-school OIDC/SAML identity provider metadata (SEC-03).
/// </summary>
public sealed class IdpConfig : Entity
{
    public IdpProviderType ProviderType { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Authority { get; private set; }
    public string? ClientId { get; private set; }
    public string? MetadataXml { get; private set; }
    public string? MetadataUrl { get; private set; }
    public bool IsEnabled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private IdpConfig()
    {
    }

    private IdpConfig(
        Guid id,
        IdpProviderType providerType,
        string name,
        string? authority,
        string? clientId,
        string? metadataXml,
        string? metadataUrl,
        bool isEnabled) : base(id)
    {
        ProviderType = providerType;
        Name = name;
        Authority = authority;
        ClientId = clientId;
        MetadataXml = metadataXml;
        MetadataUrl = metadataUrl;
        IsEnabled = isEnabled;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static IdpConfig Create(
        IdpProviderType providerType,
        string name,
        string? authority = null,
        string? clientId = null,
        string? metadataXml = null,
        string? metadataUrl = null,
        bool isEnabled = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("IdP name is required.", nameof(name));
        }

        if (providerType == IdpProviderType.Oidc && string.IsNullOrWhiteSpace(authority))
        {
            throw new ArgumentException("OIDC authority is required.", nameof(authority));
        }

        if (providerType == IdpProviderType.Saml
            && string.IsNullOrWhiteSpace(metadataXml)
            && string.IsNullOrWhiteSpace(metadataUrl))
        {
            throw new ArgumentException("SAML metadata XML or metadata URL is required.");
        }

        return new IdpConfig(
            Guid.CreateVersion7(),
            providerType,
            name.Trim(),
            string.IsNullOrWhiteSpace(authority) ? null : authority.Trim(),
            string.IsNullOrWhiteSpace(clientId) ? null : clientId.Trim(),
            string.IsNullOrWhiteSpace(metadataXml) ? null : metadataXml,
            string.IsNullOrWhiteSpace(metadataUrl) ? null : metadataUrl.Trim(),
            isEnabled);
    }

    public void Enable() => IsEnabled = true;

    public void Disable() => IsEnabled = false;

    public void UpdateMetadata(string? metadataXml, string? metadataUrl)
    {
        if (ProviderType == IdpProviderType.Saml
            && string.IsNullOrWhiteSpace(metadataXml)
            && string.IsNullOrWhiteSpace(metadataUrl))
        {
            throw new ArgumentException("SAML metadata XML or metadata URL is required.");
        }

        MetadataXml = string.IsNullOrWhiteSpace(metadataXml) ? null : metadataXml;
        MetadataUrl = string.IsNullOrWhiteSpace(metadataUrl) ? null : metadataUrl.Trim();
    }
}
