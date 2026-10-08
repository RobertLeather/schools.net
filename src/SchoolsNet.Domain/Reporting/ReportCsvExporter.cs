using System.Text;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-03: RFC 4180 CSV for a standard report result.</summary>
public static class ReportCsvExporter
{
    public static string Export(ReportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var builder = new StringBuilder();
        builder.AppendLine(Escape(result.Title));
        builder.AppendLine($"{Escape("From")},{Escape(result.From.ToString("yyyy-MM-dd"))}");
        builder.AppendLine($"{Escape("To")},{Escape(result.To.ToString("yyyy-MM-dd"))}");
        builder.AppendLine();

        foreach (var table in result.Tables)
        {
            builder.AppendLine(Escape(table.Title));
            builder.AppendLine(string.Join(',', table.Columns.Select(c => Escape(c.Header))));
            foreach (var row in table.Rows)
            {
                builder.AppendLine(string.Join(',', row.Select(Escape)));
            }

            foreach (var pair in table.Summary.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                builder.AppendLine($"{Escape(pair.Key)},{Escape(pair.Value)}");
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    public static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }
}
