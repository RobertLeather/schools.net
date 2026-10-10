namespace SchoolsNet.Application.Website;

public sealed record WebsiteEditorDto(
    Guid Id,
    string SchoolName,
    string? Urn,
    string Phase,
    string? Address,
    string? Phone,
    string? Email,
    string? PublicQueryContact,
    string? SencoName,
    bool CanEdit,
    IReadOnlyList<WebsitePageDto> Pages,
    IReadOnlyList<WebsiteComplianceDto> Compliance);

public sealed record WebsitePageDto(
    Guid Id,
    Guid? ParentPageId,
    string Title,
    string Slug,
    int SortOrder,
    string Kind,
    string? ComplianceItemId,
    bool IsPublished,
    bool IsWelcome,
    string? AudienceYearGroup,
    Guid? AudienceGroupId,
    IReadOnlyList<WebsiteRowDto> Rows);

public sealed record WebsiteRowDto(
    Guid Id,
    string Template,
    IReadOnlyList<WebsiteColumnDto> Columns);

public sealed record WebsiteColumnDto(IReadOnlyList<WebsiteBlockDto> Blocks);

public sealed record WebsiteBlockDto(
    Guid Id,
    string Type,
    string? Text,
    string? AltText,
    string? Url,
    string? Heading,
    IReadOnlyList<string>? Headers,
    IReadOnlyList<IReadOnlyList<string>>? TableRows,
    Guid? LinkedPageId,
    DateOnly? OnDate,
    int? Year,
    int? Month,
    string? AudienceYearGroup,
    Guid? AudienceGroupId);

public sealed record WebsiteComplianceDto(
    string Id,
    bool Satisfied,
    Guid? PageId,
    string? ExternalUrl);

public sealed record PublicWebsiteDto(
    string SchoolName,
    string? Urn,
    string Phase,
    string? Address,
    string? Phone,
    string? Email,
    string? PublicQueryContact,
    string? SencoName,
    IReadOnlyList<WebsitePageDto> Pages,
    IReadOnlyList<PublicNoticeDto> Notices,
    IReadOnlyList<PublicStatutoryDto> Statutory);

public sealed record PublicNoticeDto(
    Guid Id,
    string Title,
    string Slug,
    string? YearGroup,
    Guid? GroupId,
    string? GroupName);

public sealed record PublicStatutoryDto(
    string Id,
    string? PageSlug,
    string? ExternalUrl);

public sealed record UpdateWebsiteContactCommand(
    string? Address,
    string? Phone,
    string? Email,
    string? PublicQueryContact,
    string? SencoName);

public sealed record SetWebsitePublicationLinkCommand(string RequirementId, string? Url);

public sealed record AddWebsitePageCommand(
    Guid ParentPageId,
    string Title,
    string Kind,
    string? ComplianceItemId,
    string? AudienceYearGroup,
    Guid? AudienceGroupId);

public sealed record UpdateWebsitePageCommand(
    Guid PageId,
    string Title,
    string? AudienceYearGroup,
    Guid? AudienceGroupId);

public sealed record DeleteWebsitePageCommand(Guid PageId);

public sealed record SetWebsitePagePublishedCommand(Guid PageId, bool IsPublished);

public sealed record AddWebsiteRowCommand(Guid PageId, string Template);

public sealed record ApplyWebsiteTemplateCommand(Guid PageId, Guid RowId, string Template);

public sealed record RemoveWebsiteRowCommand(Guid PageId, Guid RowId);

public sealed record WebsiteBlockCommand(
    Guid PageId,
    Guid? RowId,
    int ColumnIndex,
    Guid? BlockId,
    string Type,
    string? Text,
    string? AltText,
    string? Url,
    string? Heading,
    IReadOnlyList<string>? Headers,
    IReadOnlyList<IReadOnlyList<string>>? TableRows,
    Guid? LinkedPageId,
    DateOnly? OnDate,
    int? Year,
    int? Month,
    string? AudienceYearGroup,
    Guid? AudienceGroupId,
    bool LinkAsSubPage);

public sealed record RemoveWebsiteBlockCommand(Guid PageId, Guid BlockId);
