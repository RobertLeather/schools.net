using SchoolsNet.Domain.Common;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Domain.Website;

/// <summary>
/// One DfE school website for the current school database. School name, URN, and phase
/// are bound from the tenant so the site cannot describe a different school.
/// </summary>
public sealed class SchoolWebsite : AggregateRoot
{
    private readonly List<WebsitePage> _pages = [];
    private readonly List<WebsitePublicationLink> _links = [];

    public string SchoolName { get; private set; } = null!;
    public string? Urn { get; private set; }
    public SchoolPhase Phase { get; private set; }
    public string? Address { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? PublicQueryContact { get; private set; }
    public string? SencoName { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<WebsitePage> Pages => _pages;
    public IReadOnlyList<WebsitePublicationLink> Links => _links;

    public bool HasPublishedContactDetails =>
        !string.IsNullOrWhiteSpace(Address)
        && !string.IsNullOrWhiteSpace(Phone)
        && !string.IsNullOrWhiteSpace(PublicQueryContact);

    private SchoolWebsite()
    {
    }

    private SchoolWebsite(Guid id) : base(id)
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static SchoolWebsite Open(string schoolName, string? urn, SchoolPhase phase)
    {
        var site = new SchoolWebsite(Guid.CreateVersion7());
        site._pages.Add(WebsitePage.CreateWelcome(site.Id));
        site.BindSchoolIdentity(schoolName, urn, phase);
        site.Raise(new SchoolWebsiteOpened(site.Id, site.SchoolName));
        return site;
    }

    public bool BindSchoolIdentity(string schoolName, string? urn, SchoolPhase phase)
    {
        if (string.IsNullOrWhiteSpace(schoolName))
        {
            throw new ArgumentException("School name is required.", nameof(schoolName));
        }

        var name = schoolName.Trim();
        if (name.Length > 200)
        {
            throw new ArgumentException("School name must be at most 200 characters.", nameof(schoolName));
        }

        var urnValue = string.IsNullOrWhiteSpace(urn) ? null : urn.Trim();
        if (urnValue is { Length: > 16 })
        {
            throw new ArgumentException("URN must be at most 16 characters.", nameof(urn));
        }

        var changed = SchoolName != name || Urn != urnValue || Phase != phase;
        SchoolName = name;
        Urn = urnValue;
        Phase = phase;
        changed |= EnsureComplianceDrafts();
        if (changed)
        {
            UpdatedAt = DateTimeOffset.UtcNow;
        }

        return changed;
    }

    public void UpdateContact(string? address, string? phone, string? email, string? publicQueryContact, string? sencoName)
    {
        Address = Limit(address, 500, "Address");
        Phone = Limit(phone, 40, "Telephone");
        Email = NormaliseEmail(email);
        PublicQueryContact = Limit(publicQueryContact, 200, "Queries contact");
        SencoName = Limit(sencoName, 200, "SENCO");
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public WebsitePage AddPage(
        Guid parentPageId,
        string title,
        string kind,
        string? complianceItemId,
        string? audienceYearGroup,
        Guid? audienceGroupId)
    {
        var parent = FindPage(parentPageId);
        if (!string.IsNullOrWhiteSpace(complianceItemId))
        {
            var requirementId = DfePublicationCatalogue.Normalise(complianceItemId);
            if (!DfePublicationCatalogue.Applies(requirementId, Phase))
            {
                throw new ArgumentException("That statutory item does not apply to this school phase.", nameof(complianceItemId));
            }

            if (_pages.Any(page => page.ComplianceItemId == requirementId))
            {
                throw new InvalidOperationException("A page already exists for that statutory item.");
            }
        }

        var slug = WebsitePage.UniqueSlug(title, _pages.Select(page => page.Slug));
        var sortOrder = _pages.Where(page => page.ParentPageId == parent.Id).Select(page => page.SortOrder).DefaultIfEmpty(0).Max() + 1;
        var page = WebsitePage.Create(
            Id,
            parent.Id,
            title,
            slug,
            sortOrder,
            kind,
            complianceItemId,
            audienceYearGroup,
            audienceGroupId);
        _pages.Add(page);
        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new WebsitePageAdded(Id, page.Id, page.Slug));
        return page;
    }

    public void DeletePage(Guid pageId)
    {
        var page = FindPage(pageId);
        if (page.IsWelcome)
        {
            throw new InvalidOperationException("The welcome page cannot be deleted.");
        }

        if (_pages.Any(candidate => candidate.ParentPageId == page.Id))
        {
            throw new InvalidOperationException("Delete child pages before deleting this page.");
        }

        _pages.Remove(page);
        foreach (var remaining in _pages)
        {
            var document = remaining.ReadContent();
            if (document.RemoveLinksTo(page.Id))
            {
                remaining.WriteContent(document);
            }
        }

        UpdatedAt = DateTimeOffset.UtcNow;
        Raise(new WebsitePageDeleted(Id, page.Id));
    }

    public void RenamePage(Guid pageId, string title) => FindPage(pageId).Rename(title);

    public void SetPagePublished(Guid pageId, bool isPublished) => FindPage(pageId).SetPublished(isPublished);

    public void SetNoticeAudience(Guid pageId, string? yearGroup, Guid? groupId)
    {
        var page = FindPage(pageId);
        if (page.Kind != WebsitePageKinds.Notice)
        {
            throw new InvalidOperationException("Audience applies to parent notices.");
        }

        page.SetAudience(page.Kind, yearGroup, groupId);
    }

    public WebsiteRow AddRow(Guid pageId, string template)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        var row = document.AddRow(template);
        page.WriteContent(document);
        return row;
    }

    public void ApplyTemplate(Guid pageId, Guid rowId, string template)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        document.ApplyTemplate(rowId, template);
        page.WriteContent(document);
    }

    public void RemoveRow(Guid pageId, Guid rowId)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        if (!document.RemoveRow(rowId))
        {
            throw new InvalidOperationException("Layout row was not found.");
        }

        page.WriteContent(document);
    }

    public void InsertBlock(Guid pageId, Guid rowId, int columnIndex, WebsiteBlock block)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        document.InsertBlock(rowId, columnIndex, block);
        page.WriteContent(document);
    }

    public void AttachAsSubPage(Guid hostPageId, Guid targetPageId)
    {
        var host = FindPage(hostPageId);
        var target = FindPage(targetPageId);
        if (target.Id == host.Id)
        {
            throw new InvalidOperationException("A page cannot link to itself as a sub-page.");
        }

        if (target.IsWelcome)
        {
            throw new InvalidOperationException("The welcome page stays at the root of the site.");
        }

        if (IsAncestor(target.Id, host.Id))
        {
            throw new InvalidOperationException("That link would create a cycle in the page hierarchy.");
        }

        if (target.ParentPageId != host.Id)
        {
            target.Reparent(host.Id);
        }
    }

    public void InsertPageLink(Guid pageId, Guid rowId, int columnIndex, Guid targetPageId, string? text, bool asSubPage)
    {
        if (asSubPage)
        {
            AttachAsSubPage(pageId, targetPageId);
        }
        else
        {
            _ = FindPage(targetPageId);
        }

        var host = FindPage(pageId);
        var target = FindPage(targetPageId);
        var document = host.ReadContent();
        document.InsertBlock(rowId, columnIndex, WebsiteBlock.PageLinkBlock(target.Id, text ?? target.Title));
        host.WriteContent(document);
    }

    public void ReplaceBlock(Guid pageId, Guid blockId, WebsiteBlock replacement)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        document.ReplaceBlock(blockId, replacement);
        page.WriteContent(document);
    }

    public void RemoveBlock(Guid pageId, Guid blockId)
    {
        var page = FindPage(pageId);
        var document = page.ReadContent();
        if (!document.RemoveBlock(blockId))
        {
            throw new InvalidOperationException("Content block was not found.");
        }

        page.WriteContent(document);
    }

    public void SetExternalPublication(string requirementId, string? url)
    {
        var id = DfePublicationCatalogue.Normalise(requirementId);
        if (!DfePublicationCatalogue.Applies(id, Phase))
        {
            throw new ArgumentException("That statutory item does not apply to this school phase.", nameof(requirementId));
        }

        var existing = _links.FirstOrDefault(link => link.RequirementId == id);
        if (string.IsNullOrWhiteSpace(url))
        {
            if (existing is not null)
            {
                _links.Remove(existing);
                UpdatedAt = DateTimeOffset.UtcNow;
            }

            return;
        }

        var absolute = url.Trim();
        if (!Uri.TryCreate(absolute, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException("External publication links must be https URLs.", nameof(url));
        }

        if (absolute.Length > 500)
        {
            throw new ArgumentException("External publication link must be at most 500 characters.", nameof(url));
        }

        if (existing is null)
        {
            _links.Add(WebsitePublicationLink.Create(Id, id, absolute));
        }
        else
        {
            existing.SetUrl(absolute);
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public IReadOnlyList<WebsiteComplianceItem> EvaluateCompliance()
    {
        return DfePublicationCatalogue.For(Phase).Select(requirement =>
        {
            var page = _pages.FirstOrDefault(candidate =>
                candidate.ComplianceItemId == requirement.Id && candidate.IsPublished);
            var link = _links.FirstOrDefault(candidate => candidate.RequirementId == requirement.Id);
            var contactSatisfied = requirement.Id == DfePublicationCatalogue.ContactDetails && HasPublishedContactDetails;
            return new WebsiteComplianceItem(
                requirement.Id,
                contactSatisfied || page is not null || link is not null,
                page?.Id,
                link?.Url);
        }).ToList();
    }

    public WebsitePage Welcome =>
        _pages.Single(page => page.IsWelcome);

    public WebsitePage FindPage(Guid pageId) =>
        _pages.FirstOrDefault(page => page.Id == pageId)
        ?? throw new InvalidOperationException("Page was not found.");

    private bool EnsureComplianceDrafts()
    {
        var welcome = _pages.FirstOrDefault(page => page.IsWelcome);
        if (welcome is null)
        {
            return false;
        }

        var added = false;
        foreach (var requirement in DfePublicationCatalogue.For(Phase))
        {
            if (requirement.Id == DfePublicationCatalogue.ContactDetails)
            {
                continue;
            }

            if (_pages.Any(page => page.ComplianceItemId == requirement.Id))
            {
                continue;
            }

            var slug = WebsitePage.UniqueSlug(requirement.Title, _pages.Select(page => page.Slug));
            var sortOrder = _pages.Where(page => page.ParentPageId == welcome.Id).Select(page => page.SortOrder).DefaultIfEmpty(0).Max() + 1;
            _pages.Add(WebsitePage.Create(
                Id,
                welcome.Id,
                requirement.Title,
                slug,
                sortOrder,
                WebsitePageKinds.Page,
                requirement.Id,
                null,
                null));
            added = true;
        }

        return added;
    }

    private bool IsAncestor(Guid ancestorId, Guid pageId)
    {
        var current = _pages.FirstOrDefault(page => page.Id == pageId);
        var guard = 0;
        while (current?.ParentPageId is Guid parentId)
        {
            if (parentId == ancestorId)
            {
                return true;
            }

            current = _pages.FirstOrDefault(page => page.Id == parentId);
            if (++guard > 100)
            {
                throw new InvalidOperationException("Page hierarchy is too deep.");
            }
        }

        return false;
    }

    private static string? Limit(string? value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > max)
        {
            throw new ArgumentException($"{name} must be at most {max} characters.");
        }

        return trimmed;
    }

    private static string? NormaliseEmail(string? email)
    {
        var value = Limit(email, 320, "Email");
        if (value is null)
        {
            return null;
        }

        var at = value.IndexOf('@');
        if (at <= 0 || at != value.LastIndexOf('@') || !value[(at + 1)..].Contains('.'))
        {
            throw new ArgumentException("Email address is not valid.");
        }

        return value.ToLowerInvariant();
    }
}

public sealed record WebsiteComplianceItem(string RequirementId, bool Satisfied, Guid? PageId, string? ExternalUrl);

public sealed class WebsitePublicationLink : Entity
{
    public Guid WebsiteId { get; private set; }
    public string RequirementId { get; private set; } = null!;
    public string Url { get; private set; } = null!;

    private WebsitePublicationLink()
    {
    }

    private WebsitePublicationLink(Guid id, Guid websiteId, string requirementId, string url) : base(id)
    {
        WebsiteId = websiteId;
        RequirementId = requirementId;
        Url = url;
    }

    internal static WebsitePublicationLink Create(Guid websiteId, string requirementId, string url) =>
        new(Guid.CreateVersion7(), websiteId, requirementId, url);

    internal void SetUrl(string url) => Url = url;
}

public sealed record SchoolWebsiteOpened(Guid WebsiteId, string SchoolName) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record WebsitePageAdded(Guid WebsiteId, Guid PageId, string Slug) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}

public sealed record WebsitePageDeleted(Guid WebsiteId, Guid PageId) : IDomainEvent
{
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
