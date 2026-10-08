namespace SchoolsNet.Domain.Reporting;

public sealed record ReportColumn(string Key, string Header, bool Sensitive = false);

public sealed class ReportTable
{
    public string Title { get; }
    public IReadOnlyList<ReportColumn> Columns { get; }
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }
    public IReadOnlyDictionary<string, string> Summary { get; }

    public ReportTable(
        string title,
        IReadOnlyList<ReportColumn> columns,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyDictionary<string, string>? summary = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Table title is required.", nameof(title));
        }

        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        Title = title.Trim();
        Columns = columns;
        Rows = rows;
        Summary = summary ?? new Dictionary<string, string>();
    }

    public ReportTable WithoutSensitiveColumns()
    {
        var keep = Columns
            .Select((column, index) => (column, index))
            .Where(pair => !pair.column.Sensitive)
            .ToList();
        if (keep.Count == Columns.Count)
        {
            return this;
        }

        var columns = keep.Select(pair => pair.column).ToList();
        var rows = Rows
            .Select(row => (IReadOnlyList<string>)keep.Select(pair => pair.index < row.Count ? row[pair.index] : string.Empty).ToList())
            .ToList();
        return new ReportTable(Title, columns, rows, Summary);
    }
}

public sealed class ReportResult
{
    public string ReportId { get; }
    public string Title { get; }
    public string Category { get; }
    public DateOnly From { get; }
    public DateOnly To { get; }
    public bool IncludedSensitiveFields { get; }
    public IReadOnlyList<ReportTable> Tables { get; }

    public ReportResult(
        string reportId,
        string title,
        string category,
        DateOnly from,
        DateOnly to,
        bool includedSensitiveFields,
        IReadOnlyList<ReportTable> tables)
    {
        ReportId = ReportIds.Normalise(reportId);
        Title = title.Trim();
        Category = ReportCategories.Normalise(category);
        From = from;
        To = to;
        IncludedSensitiveFields = includedSensitiveFields;
        Tables = tables;
    }

    public int RowCount => Tables.Sum(t => t.Rows.Count);

    public ReportResult WithoutSensitiveColumns()
    {
        if (!IncludedSensitiveFields && Tables.All(t => t.Columns.All(c => !c.Sensitive)))
        {
            return this;
        }

        return new ReportResult(
            ReportId,
            Title,
            Category,
            From,
            To,
            includedSensitiveFields: false,
            Tables.Select(t => t.WithoutSensitiveColumns()).ToList());
    }
}
