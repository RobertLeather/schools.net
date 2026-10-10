using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Application.Website;

public sealed class GetSchoolWebsiteHandler
{
    private readonly WebsiteWorkspace _workspace;

    public GetSchoolWebsiteHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(CancellationToken cancellationToken = default) =>
        _workspace.GetEditorAsync(cancellationToken);
}

public sealed class GetPublicSchoolWebsiteHandler
{
    private readonly WebsiteWorkspace _workspace;

    public GetPublicSchoolWebsiteHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<PublicWebsiteDto>> HandleAsync(CancellationToken cancellationToken = default) =>
        _workspace.GetPublicAsync(cancellationToken);
}

public sealed class UpdateWebsiteContactHandler
{
    private readonly WebsiteWorkspace _workspace;

    public UpdateWebsiteContactHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(UpdateWebsiteContactCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.UpdateContact(command.Address, command.Phone, command.Email, command.PublicQueryContact, command.SencoName);
                return Task.CompletedTask;
            },
            "website.contact_updated",
            "Updated school website contact details.",
            cancellationToken);
}

public sealed class SetWebsitePublicationLinkHandler
{
    private readonly WebsiteWorkspace _workspace;

    public SetWebsitePublicationLinkHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(SetWebsitePublicationLinkCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.SetExternalPublication(command.RequirementId, command.Url);
                return Task.CompletedTask;
            },
            "website.publication_linked",
            $"Set an external link for {command.RequirementId}.",
            cancellationToken);
}

public sealed class AddWebsitePageHandler
{
    private readonly WebsiteWorkspace _workspace;

    public AddWebsitePageHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public async Task<Result<WebsiteEditorDto>> HandleAsync(AddWebsitePageCommand command, CancellationToken cancellationToken = default)
    {
        var group = await _workspace.RequireGroupAsync(command.AudienceGroupId, cancellationToken);
        if (group is not null)
        {
            return Result.Failure<WebsiteEditorDto>(group.ErrorCode!, group.ErrorMessage!);
        }

        return await _workspace.EditAsync(
            site =>
            {
                site.AddPage(
                    command.ParentPageId,
                    command.Title,
                    command.Kind,
                    command.ComplianceItemId,
                    command.AudienceYearGroup,
                    command.AudienceGroupId);
                return Task.CompletedTask;
            },
            "website.page_added",
            $"Added website page {command.Title}.",
            cancellationToken);
    }
}

public sealed class UpdateWebsitePageHandler
{
    private readonly WebsiteWorkspace _workspace;

    public UpdateWebsitePageHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public async Task<Result<WebsiteEditorDto>> HandleAsync(UpdateWebsitePageCommand command, CancellationToken cancellationToken = default)
    {
        var group = await _workspace.RequireGroupAsync(command.AudienceGroupId, cancellationToken);
        if (group is not null)
        {
            return Result.Failure<WebsiteEditorDto>(group.ErrorCode!, group.ErrorMessage!);
        }

        return await _workspace.EditAsync(
            site =>
            {
                site.RenamePage(command.PageId, command.Title);
                var page = site.FindPage(command.PageId);
                if (page.Kind == WebsitePageKinds.Notice)
                {
                    site.SetNoticeAudience(command.PageId, command.AudienceYearGroup, command.AudienceGroupId);
                }

                return Task.CompletedTask;
            },
            "website.page_updated",
            "Updated a website page.",
            cancellationToken);
    }
}

public sealed class DeleteWebsitePageHandler
{
    private readonly WebsiteWorkspace _workspace;

    public DeleteWebsitePageHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(DeleteWebsitePageCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.DeletePage(command.PageId);
                return Task.CompletedTask;
            },
            "website.page_deleted",
            "Deleted a website page.",
            cancellationToken);
}

public sealed class SetWebsitePagePublishedHandler
{
    private readonly WebsiteWorkspace _workspace;

    public SetWebsitePagePublishedHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(SetWebsitePagePublishedCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.SetPagePublished(command.PageId, command.IsPublished);
                return Task.CompletedTask;
            },
            "website.page_published",
            command.IsPublished ? "Published a website page." : "Unpublished a website page.",
            cancellationToken);
}

public sealed class AddWebsiteRowHandler
{
    private readonly WebsiteWorkspace _workspace;

    public AddWebsiteRowHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(AddWebsiteRowCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.AddRow(command.PageId, command.Template);
                return Task.CompletedTask;
            },
            "website.row_added",
            "Added a website layout row.",
            cancellationToken);
}

public sealed class ApplyWebsiteTemplateHandler
{
    private readonly WebsiteWorkspace _workspace;

    public ApplyWebsiteTemplateHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(ApplyWebsiteTemplateCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.ApplyTemplate(command.PageId, command.RowId, command.Template);
                return Task.CompletedTask;
            },
            "website.template_applied",
            "Applied a website layout template.",
            cancellationToken);
}

public sealed class RemoveWebsiteRowHandler
{
    private readonly WebsiteWorkspace _workspace;

    public RemoveWebsiteRowHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(RemoveWebsiteRowCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.RemoveRow(command.PageId, command.RowId);
                return Task.CompletedTask;
            },
            "website.row_removed",
            "Removed a website layout row.",
            cancellationToken);
}

public sealed class InsertWebsiteBlockHandler
{
    private readonly WebsiteWorkspace _workspace;

    public InsertWebsiteBlockHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public async Task<Result<WebsiteEditorDto>> HandleAsync(WebsiteBlockCommand command, CancellationToken cancellationToken = default)
    {
        var group = await _workspace.RequireGroupAsync(command.AudienceGroupId, cancellationToken);
        if (group is not null)
        {
            return Result.Failure<WebsiteEditorDto>(group.ErrorCode!, group.ErrorMessage!);
        }

        return await _workspace.EditAsync(
            site =>
            {
                if (command.RowId is null)
                {
                    throw new ArgumentException("Select a layout row before inserting content.");
                }

                if (command.Type == WebsiteBlockTypes.PageLink)
                {
                    if (command.LinkedPageId is null)
                    {
                        throw new ArgumentException("Choose a page to link.");
                    }

                    site.InsertPageLink(
                        command.PageId,
                        command.RowId.Value,
                        command.ColumnIndex,
                        command.LinkedPageId.Value,
                        command.Text,
                        command.LinkAsSubPage);
                }
                else
                {
                    site.InsertBlock(command.PageId, command.RowId.Value, command.ColumnIndex, WebsiteBlockFactory.Create(command));
                }

                return Task.CompletedTask;
            },
            "website.block_inserted",
            "Inserted website content.",
            cancellationToken);
    }
}

public sealed class UpdateWebsiteBlockHandler
{
    private readonly WebsiteWorkspace _workspace;

    public UpdateWebsiteBlockHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public async Task<Result<WebsiteEditorDto>> HandleAsync(WebsiteBlockCommand command, CancellationToken cancellationToken = default)
    {
        var group = await _workspace.RequireGroupAsync(command.AudienceGroupId, cancellationToken);
        if (group is not null)
        {
            return Result.Failure<WebsiteEditorDto>(group.ErrorCode!, group.ErrorMessage!);
        }

        return await _workspace.EditAsync(
            site =>
            {
                if (command.BlockId is null)
                {
                    throw new ArgumentException("Content block is required.");
                }

                if (command.Type == WebsiteBlockTypes.PageLink && command.LinkAsSubPage && command.LinkedPageId is Guid targetId)
                {
                    site.AttachAsSubPage(command.PageId, targetId);
                }

                site.ReplaceBlock(command.PageId, command.BlockId.Value, WebsiteBlockFactory.Create(command));
                return Task.CompletedTask;
            },
            "website.block_updated",
            "Updated website content.",
            cancellationToken);
    }
}

public sealed class RemoveWebsiteBlockHandler
{
    private readonly WebsiteWorkspace _workspace;

    public RemoveWebsiteBlockHandler(WebsiteWorkspace workspace) => _workspace = workspace;

    public Task<Result<WebsiteEditorDto>> HandleAsync(RemoveWebsiteBlockCommand command, CancellationToken cancellationToken = default) =>
        _workspace.EditAsync(
            site =>
            {
                site.RemoveBlock(command.PageId, command.BlockId);
                return Task.CompletedTask;
            },
            "website.block_removed",
            "Removed website content.",
            cancellationToken);
}

internal static class WebsiteBlockFactory
{
    public static WebsiteBlock Create(WebsiteBlockCommand command)
    {
        var type = command.Type.Trim().ToLowerInvariant();
        return type switch
        {
            WebsiteBlockTypes.Text => WebsiteBlock.TextBlock(command.Text ?? string.Empty),
            WebsiteBlockTypes.Image => WebsiteBlock.ImageBlock(command.Url ?? string.Empty, command.AltText ?? string.Empty),
            WebsiteBlockTypes.Table => WebsiteBlock.TableBlock(command.Headers ?? [], command.TableRows ?? []),
            WebsiteBlockTypes.Calendar => WebsiteBlock.CalendarBlock(command.Year ?? 0, command.Month ?? 0),
            WebsiteBlockTypes.Event => WebsiteBlock.EventBlock(command.Heading ?? string.Empty, command.OnDate ?? default, command.Text),
            WebsiteBlockTypes.PageLink => WebsiteBlock.PageLinkBlock(command.LinkedPageId ?? Guid.Empty, command.Text),
            WebsiteBlockTypes.HorizontalRule => WebsiteBlock.RuleBlock(),
            WebsiteBlockTypes.ParentNotice => WebsiteBlock.NoticeBlock(
                command.Heading ?? string.Empty,
                command.Text ?? string.Empty,
                command.AudienceYearGroup,
                command.AudienceGroupId),
            _ => throw new ArgumentException("Content block type is not recognised.")
        };
    }
}
