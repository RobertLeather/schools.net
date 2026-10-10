using Bunit;
using SchoolsNet.Website.Components.Website;

namespace SchoolsNet.Website.Tests.Components;

public sealed class WebsiteEditorFrameTests : BunitContext
{
    [Fact]
    public void Frame_lays_out_three_panels_and_ghosts_insert_until_a_row_is_selected()
    {
        var cut = Render<WebsiteEditorFrame>(parameters => parameters
            .Add(component => component.HierarchyLabel, "Page hierarchy")
            .Add(component => component.EditorLabel, "Page editor")
            .Add(component => component.TemplatesLabel, "Layout templates")
            .Add(component => component.InsertEnabled, false)
            .Add(component => component.TemplatesEnabled, true)
            .Add(component => component.InsertTools, [new WebsiteEditorFrame.EditorAction("text", "Text")])
            .Add(component => component.Templates, [new WebsiteEditorFrame.EditorAction("single", "Single panel")])
            .Add(component => component.Hierarchy, "<p>Welcome</p>")
            .Add(component => component.Editor, "<p>Body</p>"));

        Assert.Contains("website-editor__hierarchy", cut.Markup);
        Assert.Contains("website-editor__editor", cut.Markup);
        Assert.Contains("website-editor__templates", cut.Markup);
        Assert.Contains("15% 60% 25%", cut.Markup);
        Assert.Contains("--website-editor-columns", cut.Markup);
        Assert.DoesNotContain("app-sidebar", cut.Markup);

        var insert = cut.Find(".website-editor__editor .editor-tool");
        Assert.True(insert.HasAttribute("disabled"));
        Assert.Equal("Text", insert.TextContent);

        var template = cut.Find(".website-editor__templates .editor-tool");
        Assert.False(template.HasAttribute("disabled"));
        Assert.Equal("Single panel", template.TextContent);
    }
}
