using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Application.Website;

internal static class WebsiteMapper
{
    public static WebsiteEditorDto ToEditor(SchoolWebsite site, bool canEdit) =>
        new(
            site.Id,
            site.SchoolName,
            site.Urn,
            site.Phase.ToString(),
            site.Address,
            site.Phone,
            site.Email,
            site.PublicQueryContact,
            site.SencoName,
            canEdit,
            site.Pages.OrderBy(page => page.SortOrder).Select(ToPage).ToList(),
            site.EvaluateCompliance().Select(item => new WebsiteComplianceDto(item.RequirementId, item.Satisfied, item.PageId, item.ExternalUrl)).ToList());

    public static WebsiteEditorDto EmptyEditor(Tenant tenant) =>
        new(
            Guid.Empty,
            tenant.Name,
            tenant.Urn,
            tenant.Phase.ToString(),
            null,
            null,
            null,
            null,
            null,
            false,
            [],
            DfePublicationCatalogue.For(tenant.Phase)
                .Select(item => new WebsiteComplianceDto(item.Id, false, null, null))
                .ToList());

    public static PublicWebsiteDto ToPublic(
        Tenant tenant,
        SchoolWebsite? site,
        IReadOnlyDictionary<Guid, string> groupNames)
    {
        var published = site?.Pages.Where(page => page.IsPublished).OrderBy(page => page.SortOrder).ToList()
            ?? [];
        var notices = published
            .Where(page => page.Kind == WebsitePageKinds.Notice)
            .Select(page =>
            {
                string? groupName = null;
                if (page.AudienceGroupId is Guid groupId)
                {
                    groupNames.TryGetValue(groupId, out groupName);
                }

                return new PublicNoticeDto(page.Id, page.Title, page.Slug, page.AudienceYearGroup, page.AudienceGroupId, groupName);
            })
            .ToList();

        var statutory = new List<PublicStatutoryDto>();
        if (site is not null)
        {
            foreach (var item in site.EvaluateCompliance().Where(item => item.Satisfied))
            {
                var slug = item.PageId is Guid pageId
                    ? site.Pages.FirstOrDefault(page => page.Id == pageId)?.Slug
                    : null;
                statutory.Add(new PublicStatutoryDto(item.RequirementId, slug, item.ExternalUrl));
            }
        }

        return new PublicWebsiteDto(
            tenant.Name,
            tenant.Urn,
            tenant.Phase.ToString(),
            site?.Address,
            site?.Phone,
            site?.Email,
            site?.PublicQueryContact,
            site?.SencoName,
            published.Select(ToPage).ToList(),
            notices,
            statutory);
    }

    public static WebsitePageDto ToPage(WebsitePage page)
    {
        var document = page.ReadContent();
        return new WebsitePageDto(
            page.Id,
            page.ParentPageId,
            page.Title,
            page.Slug,
            page.SortOrder,
            page.Kind,
            page.ComplianceItemId,
            page.IsPublished,
            page.IsWelcome,
            page.AudienceYearGroup,
            page.AudienceGroupId,
            document.Rows.Select(row => new WebsiteRowDto(
                row.Id,
                row.Template,
                row.Columns.Select(column => new WebsiteColumnDto(column.Blocks.Select(ToBlock).ToList())).ToList())).ToList());
    }

    private static WebsiteBlockDto ToBlock(WebsiteBlock block) =>
        new(
            block.Id,
            block.Type,
            block.Text,
            block.AltText,
            block.Url,
            block.Heading,
            block.Headers,
            block.TableRows?.Select(row => (IReadOnlyList<string>)row).ToList(),
            block.LinkedPageId,
            block.OnDate,
            block.Year,
            block.Month,
            block.AudienceYearGroup,
            block.AudienceGroupId);
}
