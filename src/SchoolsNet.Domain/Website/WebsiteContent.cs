using System.Text.Json;
using System.Text.Json.Serialization;

namespace SchoolsNet.Domain.Website;

public static class WebsitePageKinds
{
    public const string Welcome = "welcome";
    public const string Page = "page";
    public const string Notice = "notice";

    public static readonly IReadOnlyList<string> Authorable = [Page, Notice];

    public static string Normalise(string kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new ArgumentException("Page kind is required.", nameof(kind));
        }

        var value = kind.Trim().ToLowerInvariant();
        if (value is not (Welcome or Page or Notice))
        {
            throw new ArgumentException("Page kind is not recognised.", nameof(kind));
        }

        return value;
    }
}

public static class WebsiteTemplates
{
    public const string Single = "single";
    public const string Split50 = "split-50";
    public const string Split25_75 = "split-25-75";
    public const string Split75_25 = "split-75-25";
    public const string Newspaper = "newspaper";

    public static readonly IReadOnlyList<string> All = [Single, Split50, Split25_75, Split75_25, Newspaper];

    public static string Normalise(string template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            throw new ArgumentException("Layout template is required.", nameof(template));
        }

        var value = template.Trim().ToLowerInvariant();
        if (!All.Contains(value, StringComparer.Ordinal))
        {
            throw new ArgumentException("Layout template is not recognised.", nameof(template));
        }

        return value;
    }

    public static int ColumnCount(string template) => Normalise(template) switch
    {
        Single => 1,
        Split50 or Split25_75 or Split75_25 => 2,
        Newspaper => 3,
        _ => throw new ArgumentException("Layout template is not recognised.", nameof(template))
    };
}

public static class WebsiteBlockTypes
{
    public const string Text = "text";
    public const string Image = "image";
    public const string Table = "table";
    public const string Calendar = "calendar";
    public const string Event = "event";
    public const string PageLink = "page-link";
    public const string HorizontalRule = "horizontal-rule";
    public const string ParentNotice = "parent-notice";

    public static readonly IReadOnlyList<string> All =
        [Text, Image, Table, Calendar, Event, PageLink, HorizontalRule, ParentNotice];
}

public sealed class WebsiteDocument
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    public List<WebsiteRow> Rows { get; set; } = [];

    public static WebsiteDocument Empty() => new();

    public static WebsiteDocument Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty();
        }

        var document = JsonSerializer.Deserialize<WebsiteDocument>(json, JsonOptions) ?? Empty();
        document.Validate();
        return document;
    }

    public string ToJson()
    {
        Validate();
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public WebsiteRow AddRow(string template)
    {
        var row = WebsiteRow.Create(template);
        Rows.Add(row);
        return row;
    }

    public WebsiteRow FindRow(Guid rowId) =>
        Rows.FirstOrDefault(row => row.Id == rowId)
        ?? throw new InvalidOperationException("Layout row was not found.");

    public void ApplyTemplate(Guid rowId, string template) => FindRow(rowId).ApplyTemplate(template);

    public void InsertBlock(Guid rowId, int columnIndex, WebsiteBlock block)
    {
        var row = FindRow(rowId);
        if (columnIndex < 0 || columnIndex >= row.Columns.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(columnIndex), "Column is outside this layout.");
        }

        block.Validate();
        row.Columns[columnIndex].Blocks.Add(block);
    }

    public bool RemoveBlock(Guid blockId)
    {
        foreach (var row in Rows)
        {
            foreach (var column in row.Columns)
            {
                var removed = column.Blocks.RemoveAll(block => block.Id == blockId);
                if (removed > 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public bool RemoveRow(Guid rowId) => Rows.RemoveAll(row => row.Id == rowId) > 0;

    public bool RemoveLinksTo(Guid pageId)
    {
        var removed = false;
        foreach (var row in Rows)
        {
            foreach (var column in row.Columns)
            {
                removed |= column.Blocks.RemoveAll(block =>
                    block.Type == WebsiteBlockTypes.PageLink && block.LinkedPageId == pageId) > 0;
            }
        }

        return removed;
    }

    public void ReplaceBlock(Guid blockId, WebsiteBlock replacement)
    {
        replacement.Validate();
        foreach (var row in Rows)
        {
            foreach (var column in row.Columns)
            {
                var index = column.Blocks.FindIndex(block => block.Id == blockId);
                if (index < 0)
                {
                    continue;
                }

                column.Blocks[index] = replacement.WithId(blockId);
                return;
            }
        }

        throw new InvalidOperationException("Content block was not found.");
    }

    private void Validate()
    {
        foreach (var row in Rows)
        {
            var template = WebsiteTemplates.Normalise(row.Template);
            if (row.Columns.Count != WebsiteTemplates.ColumnCount(template))
            {
                throw new InvalidOperationException("Layout row columns do not match its template.");
            }

            foreach (var block in row.Columns.SelectMany(column => column.Blocks))
            {
                block.Validate();
            }
        }
    }
}

public sealed class WebsiteRow
{
    public Guid Id { get; set; }
    public string Template { get; set; } = WebsiteTemplates.Single;
    public List<WebsiteColumn> Columns { get; set; } = [];

    public static WebsiteRow Create(string template)
    {
        var row = new WebsiteRow
        {
            Id = Guid.CreateVersion7(),
            Template = WebsiteTemplates.Normalise(template)
        };
        var count = WebsiteTemplates.ColumnCount(row.Template);
        for (var i = 0; i < count; i++)
        {
            row.Columns.Add(new WebsiteColumn());
        }

        return row;
    }

    public void ApplyTemplate(string template)
    {
        var blocks = Columns.SelectMany(column => column.Blocks).ToList();
        Template = WebsiteTemplates.Normalise(template);
        var count = WebsiteTemplates.ColumnCount(Template);
        Columns = [];
        for (var i = 0; i < count; i++)
        {
            Columns.Add(new WebsiteColumn());
        }

        for (var i = 0; i < blocks.Count; i++)
        {
            Columns[i % count].Blocks.Add(blocks[i]);
        }
    }
}

public sealed class WebsiteColumn
{
    public List<WebsiteBlock> Blocks { get; set; } = [];
}

public sealed class WebsiteBlock
{
    public Guid Id { get; set; }
    public string Type { get; set; } = WebsiteBlockTypes.Text;
    public string? Text { get; set; }
    public string? AltText { get; set; }
    public string? Url { get; set; }
    public string? Heading { get; set; }
    public List<string>? Headers { get; set; }
    public List<List<string>>? TableRows { get; set; }
    public Guid? LinkedPageId { get; set; }
    public DateOnly? OnDate { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public string? AudienceYearGroup { get; set; }
    public Guid? AudienceGroupId { get; set; }

    public static WebsiteBlock TextBlock(string text) =>
        new() { Id = Guid.CreateVersion7(), Type = WebsiteBlockTypes.Text, Text = Required(text, "Text", 8000) };

    public static WebsiteBlock ImageBlock(string url, string altText) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.Image,
            Url = HttpUrl(url),
            AltText = Required(altText, "Alternative text", 300)
        };

    public static WebsiteBlock TableBlock(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (headers.Count is < 1 or > 8)
        {
            throw new ArgumentException("A table needs between 1 and 8 columns.", nameof(headers));
        }

        if (rows.Count > 30)
        {
            throw new ArgumentException("A table can have at most 30 rows.", nameof(rows));
        }

        var headerList = headers.Select(header => Required(header, "Column heading", 80)).ToList();
        var body = rows.Select(row =>
        {
            if (row.Count != headerList.Count)
            {
                throw new ArgumentException("Each table row must match the column headings.", nameof(rows));
            }

            return row.Select(cell => Limit(cell, 200)).ToList();
        }).ToList();

        return new WebsiteBlock
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.Table,
            Headers = headerList,
            TableRows = body
        };
    }

    public static WebsiteBlock CalendarBlock(int year, int month)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Calendar month is not valid.");
        }

        return new WebsiteBlock
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.Calendar,
            Year = year,
            Month = month
        };
    }

    public static WebsiteBlock EventBlock(string heading, DateOnly onDate, string? text) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.Event,
            Heading = Required(heading, "Event title", 200),
            OnDate = onDate,
            Text = Optional(text, 2000)
        };

    public static WebsiteBlock PageLinkBlock(Guid pageId, string? text)
    {
        if (pageId == Guid.Empty)
        {
            throw new ArgumentException("Linked page is required.", nameof(pageId));
        }

        return new WebsiteBlock
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.PageLink,
            LinkedPageId = pageId,
            Text = Optional(text, 200)
        };
    }

    public static WebsiteBlock RuleBlock() =>
        new() { Id = Guid.CreateVersion7(), Type = WebsiteBlockTypes.HorizontalRule };

    public static WebsiteBlock NoticeBlock(string heading, string text, string? yearGroup, Guid? groupId) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Type = WebsiteBlockTypes.ParentNotice,
            Heading = Required(heading, "Notice title", 200),
            Text = Required(text, "Notice", 4000),
            AudienceYearGroup = AudienceYear(yearGroup),
            AudienceGroupId = groupId == Guid.Empty ? null : groupId
        };

    public WebsiteBlock WithId(Guid id)
    {
        Id = id;
        return this;
    }

    public void Validate()
    {
        if (Id == Guid.Empty)
        {
            throw new InvalidOperationException("Content block id is required.");
        }

        switch (Type)
        {
            case WebsiteBlockTypes.Text:
                Required(Text, "Text", 8000);
                break;
            case WebsiteBlockTypes.Image:
                HttpUrl(Url);
                Required(AltText, "Alternative text", 300);
                break;
            case WebsiteBlockTypes.Table:
                if (Headers is null || Headers.Count is < 1 or > 8)
                {
                    throw new InvalidOperationException("A table needs between 1 and 8 columns.");
                }

                if (TableRows is not null && TableRows.Any(row => row.Count != Headers.Count))
                {
                    throw new InvalidOperationException("Each table row must match the column headings.");
                }

                break;
            case WebsiteBlockTypes.Calendar:
                if (Year is < 2000 or > 2100 || Month is < 1 or > 12)
                {
                    throw new InvalidOperationException("Calendar month is not valid.");
                }

                break;
            case WebsiteBlockTypes.Event:
                Required(Heading, "Event title", 200);
                if (OnDate is null)
                {
                    throw new InvalidOperationException("Event date is required.");
                }

                break;
            case WebsiteBlockTypes.PageLink:
                if (LinkedPageId is null || LinkedPageId == Guid.Empty)
                {
                    throw new InvalidOperationException("Linked page is required.");
                }

                break;
            case WebsiteBlockTypes.HorizontalRule:
                break;
            case WebsiteBlockTypes.ParentNotice:
                Required(Heading, "Notice title", 200);
                Required(Text, "Notice", 4000);
                AudienceYear(AudienceYearGroup);
                break;
            default:
                throw new InvalidOperationException("Content block type is not recognised.");
        }
    }

    internal static string? AudienceYear(string? yearGroup) => Optional(yearGroup, 16);

    private static string Required(string? value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{name} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > max)
        {
            throw new ArgumentException($"{name} must be at most {max} characters.");
        }

        return trimmed;
    }

    private static string? Optional(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > max)
        {
            throw new ArgumentException($"Value must be at most {max} characters.");
        }

        return trimmed;
    }

    private static string Limit(string? value, int max)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length > max)
        {
            throw new ArgumentException($"Value must be at most {max} characters.");
        }

        return trimmed;
    }

    private static string HttpUrl(string? url)
    {
        var value = Required(url, "Address", 500);
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("Address must be an http or https URL.");
        }

        return value;
    }
}
