using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Domain.Tests.Website;

public sealed class SchoolWebsiteTests
{
    [Fact]
    public void Opening_a_site_roots_the_welcome_page_and_binds_the_school()
    {
        var site = SchoolWebsite.Open("Oak Primary", "100001", SchoolPhase.Primary);

        Assert.Equal("Oak Primary", site.SchoolName);
        Assert.Equal("100001", site.Urn);
        var welcome = Assert.Single(site.Pages, page => page.IsWelcome);
        Assert.Null(welcome.ParentPageId);
        Assert.Equal("welcome", welcome.Slug);
        Assert.Empty(welcome.ReadContent().Rows);
    }

    [Fact]
    public void Compliance_follows_the_school_phase()
    {
        var primary = SchoolWebsite.Open("Oak Primary", null, SchoolPhase.Primary);
        var secondary = SchoolWebsite.Open("River Secondary", null, SchoolPhase.Secondary);
        var allThrough = SchoolWebsite.Open("Bridge", null, SchoolPhase.AllThrough);

        Assert.Contains(primary.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.PeSportPremium);
        Assert.DoesNotContain(primary.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Careers);
        Assert.Contains(secondary.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Careers);
        Assert.DoesNotContain(secondary.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.PeSportPremium);
        Assert.Contains(allThrough.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.Careers);
        Assert.Contains(allThrough.Pages, page => page.ComplianceItemId == DfePublicationCatalogue.PeSportPremium);
        Assert.Contains(primary.EvaluateCompliance(), item => item.RequirementId == DfePublicationCatalogue.ContactDetails && !item.Satisfied);
    }

    [Fact]
    public void Contact_details_and_a_published_page_or_https_link_satisfy_statutory_items()
    {
        var site = SchoolWebsite.Open("Oak Primary", "100001", SchoolPhase.Primary);
        site.UpdateContact("1 School Lane", "01632 960000", "office@oak.example", "Mrs Patel", "Mr Khan");
        var contact = site.EvaluateCompliance().Single(item => item.RequirementId == DfePublicationCatalogue.ContactDetails);
        Assert.True(contact.Satisfied);

        var curriculum = site.Pages.Single(page => page.ComplianceItemId == DfePublicationCatalogue.Curriculum);
        Assert.False(site.EvaluateCompliance().Single(item => item.RequirementId == DfePublicationCatalogue.Curriculum).Satisfied);
        site.SetPagePublished(curriculum.Id, true);
        Assert.True(site.EvaluateCompliance().Single(item => item.RequirementId == DfePublicationCatalogue.Curriculum).Satisfied);

        site.SetExternalPublication(DfePublicationCatalogue.Ofsted, "https://reports.ofsted.gov.uk/example");
        Assert.True(site.EvaluateCompliance().Single(item => item.RequirementId == DfePublicationCatalogue.Ofsted).Satisfied);
        Assert.Throws<ArgumentException>(() => site.SetExternalPublication(DfePublicationCatalogue.Financial, "http://example.test/accounts"));
    }

    [Fact]
    public void Welcome_page_cannot_be_deleted_and_parents_with_children_cannot()
    {
        var site = SchoolWebsite.Open("Oak Primary", null, SchoolPhase.Primary);
        Assert.Throws<InvalidOperationException>(() => site.DeletePage(site.Welcome.Id));

        var child = site.AddPage(site.Welcome.Id, "Clubs", WebsitePageKinds.Page, null, null, null);
        Assert.Throws<InvalidOperationException>(() => site.DeletePage(site.Welcome.Id));
        site.DeletePage(child.Id);
        Assert.DoesNotContain(site.Pages, page => page.Id == child.Id);
    }

    [Fact]
    public void Page_links_become_sub_pages_and_cycles_are_rejected()
    {
        var site = SchoolWebsite.Open("Oak Primary", null, SchoolPhase.Primary);
        var row = site.AddRow(site.Welcome.Id, WebsiteTemplates.Single);
        var about = site.AddPage(site.Welcome.Id, "About", WebsitePageKinds.Page, null, null, null);
        var news = site.AddPage(site.Welcome.Id, "News", WebsitePageKinds.Page, null, null, null);

        site.InsertPageLink(about.Id, site.AddRow(about.Id, WebsiteTemplates.Single).Id, 0, news.Id, "News", asSubPage: true);
        Assert.Equal(about.Id, site.FindPage(news.Id).ParentPageId);

        Assert.Throws<InvalidOperationException>(() =>
            site.InsertPageLink(news.Id, row.Id, 0, about.Id, "About", asSubPage: true));
    }

    [Fact]
    public void Templates_set_columns_and_insert_requires_a_row()
    {
        var site = SchoolWebsite.Open("Oak Primary", null, SchoolPhase.Primary);
        var row = site.AddRow(site.Welcome.Id, WebsiteTemplates.Newspaper);
        Assert.Equal(3, site.Welcome.ReadContent().Rows.Single().Columns.Count);

        site.InsertBlock(site.Welcome.Id, row.Id, 0, WebsiteBlock.TextBlock("Hello families"));
        site.ApplyTemplate(site.Welcome.Id, row.Id, WebsiteTemplates.Split50);
        var updated = site.Welcome.ReadContent().Rows.Single();
        Assert.Equal(2, updated.Columns.Count);
        Assert.Contains(updated.Columns.SelectMany(column => column.Blocks), block => block.Text == "Hello families");

        Assert.Throws<InvalidOperationException>(() =>
            site.InsertBlock(site.Welcome.Id, Guid.CreateVersion7(), 0, WebsiteBlock.TextBlock("Missing row")));
        Assert.Throws<ArgumentException>(() => WebsiteBlock.ImageBlock("https://cdn.example/logo.png", " "));
    }

    [Fact]
    public void Parent_notices_keep_the_year_group_they_are_linked_to()
    {
        var site = SchoolWebsite.Open("Oak Primary", null, SchoolPhase.Primary);
        var groupId = Guid.CreateVersion7();
        var notice = site.AddPage(site.Welcome.Id, "Trip consent", WebsitePageKinds.Notice, null, "Y3", groupId);
        Assert.Equal("Y3", notice.AudienceYearGroup);
        Assert.Equal(groupId, notice.AudienceGroupId);

        var row = site.AddRow(notice.Id, WebsiteTemplates.Single);
        site.InsertBlock(notice.Id, row.Id, 0, WebsiteBlock.NoticeBlock("Museum", "Reply by Friday.", "Y3", groupId));
        var block = notice.ReadContent().Rows.Single().Columns.Single().Blocks.Single();
        Assert.Equal(WebsiteBlockTypes.ParentNotice, block.Type);
        Assert.Equal("Y3", block.AudienceYearGroup);
    }

    [Fact]
    public void Rebinding_replaces_the_school_name_with_the_tenant_identity()
    {
        var site = SchoolWebsite.Open("Temporary", null, SchoolPhase.Primary);
        var changed = site.BindSchoolIdentity("Oak Primary", "100001", SchoolPhase.Primary);
        Assert.True(changed);
        Assert.Equal("Oak Primary", site.SchoolName);
        Assert.Equal("100001", site.Urn);
        Assert.False(site.BindSchoolIdentity("Oak Primary", "100001", SchoolPhase.Primary));
    }
}
