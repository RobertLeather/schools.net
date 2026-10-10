using SchoolsNet.Domain.Common;

namespace SchoolsNet.Domain.Website;

public sealed class WebsitePage : Entity
{
    public Guid WebsiteId { get; private set; }
    public Guid? ParentPageId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public int SortOrder { get; private set; }
    public string Kind { get; private set; } = null!;
    public string? ComplianceItemId { get; private set; }
    public bool IsPublished { get; private set; }
    public string? AudienceYearGroup { get; private set; }
    public Guid? AudienceGroupId { get; private set; }
    public string ContentJson { get; private set; } = """{"rows":[]}""";
    public DateTimeOffset UpdatedAt { get; private set; }

    public bool IsWelcome => Kind == WebsitePageKinds.Welcome;

    private WebsitePage()
    {
    }

    private WebsitePage(Guid id, Guid websiteId, Guid? parentPageId, string title, string slug, int sortOrder, string kind)
        : base(id)
    {
        WebsiteId = websiteId;
        ParentPageId = parentPageId;
        Title = title;
        Slug = slug;
        SortOrder = sortOrder;
        Kind = kind;
        UpdatedAt = DateTimeOffset.UtcNow;
        ContentJson = WebsiteDocument.Empty().ToJson();
    }

    internal static WebsitePage CreateWelcome(Guid websiteId) =>
        new(Guid.CreateVersion7(), websiteId, null, "Welcome", "welcome", 0, WebsitePageKinds.Welcome);

    internal static WebsitePage Create(
        Guid websiteId,
        Guid parentPageId,
        string title,
        string slug,
        int sortOrder,
        string kind,
        string? complianceItemId,
        string? audienceYearGroup,
        Guid? audienceGroupId)
    {
        var normalisedKind = WebsitePageKinds.Normalise(kind);
        if (normalisedKind == WebsitePageKinds.Welcome)
        {
            throw new ArgumentException("The welcome page is created with the site.", nameof(kind));
        }

        var page = new WebsitePage(
            Guid.CreateVersion7(),
            websiteId,
            parentPageId,
            RequiredTitle(title),
            slug,
            sortOrder,
            normalisedKind);

        if (!string.IsNullOrWhiteSpace(complianceItemId))
        {
            if (normalisedKind != WebsitePageKinds.Page)
            {
                throw new ArgumentException("Only a standard page can satisfy a statutory item.", nameof(complianceItemId));
            }

            page.ComplianceItemId = DfePublicationCatalogue.Normalise(complianceItemId);
        }

        page.SetAudience(normalisedKind, audienceYearGroup, audienceGroupId);
        return page;
    }

    internal void Rename(string title)
    {
        Title = RequiredTitle(title);
        Touch();
    }

    internal void Reparent(Guid parentPageId)
    {
        if (IsWelcome)
        {
            throw new InvalidOperationException("The welcome page stays at the root of the site.");
        }

        if (parentPageId == Id)
        {
            throw new InvalidOperationException("A page cannot be its own parent.");
        }

        ParentPageId = parentPageId;
        Touch();
    }

    internal void SetPublished(bool isPublished)
    {
        IsPublished = isPublished;
        Touch();
    }

    internal void SetAudience(string kind, string? yearGroup, Guid? groupId)
    {
        if (kind != WebsitePageKinds.Notice)
        {
            AudienceYearGroup = null;
            AudienceGroupId = null;
            return;
        }

        AudienceYearGroup = WebsiteBlock.AudienceYear(yearGroup);
        AudienceGroupId = groupId is null || groupId == Guid.Empty ? null : groupId;
        Touch();
    }

    public WebsiteDocument ReadContent() => WebsiteDocument.Parse(ContentJson);

    internal void WriteContent(WebsiteDocument document)
    {
        ContentJson = document.ToJson();
        Touch();
    }

    internal static string Slugify(string title)
    {
        var buffer = new char[title.Length];
        var length = 0;
        var pendingDash = false;
        foreach (var character in title.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                if (pendingDash && length > 0)
                {
                    buffer[length++] = '-';
                }

                buffer[length++] = character;
                pendingDash = false;
            }
            else
            {
                pendingDash = true;
            }
        }

        var slug = length == 0 ? "page" : new string(buffer, 0, Math.Min(length, 60)).Trim('-');
        return slug.Length == 0 ? "page" : slug;
    }

    internal static string UniqueSlug(string title, IEnumerable<string> taken)
    {
        var baseSlug = Slugify(title);
        var slug = baseSlug;
        var suffix = 2;
        var used = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
        while (!used.Add(slug))
        {
            slug = $"{baseSlug}-{suffix}";
            suffix++;
            if (suffix > 200)
            {
                throw new InvalidOperationException("Could not allocate a unique page address.");
            }
        }

        return slug;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;

    private static string RequiredTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Page title is required.", nameof(title));
        }

        var trimmed = title.Trim();
        if (trimmed.Length > 200)
        {
            throw new ArgumentException("Page title must be at most 200 characters.", nameof(title));
        }

        return trimmed;
    }
}
