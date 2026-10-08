using System.Globalization;
using System.Text;

namespace SchoolsNet.Domain.Reporting;

/// <summary>RPT-03: compact table PDF (PDF 1.4, Helvetica) with no third-party dependency.</summary>
public static class ReportPdfExporter
{
    private const float PageWidth = 595f;
    private const float PageHeight = 842f;
    private const float Margin = 40f;
    private const float TitleSize = 16f;
    private const float HeadingSize = 12f;
    private const float BodySize = 9f;
    private const float LineHeight = 12f;

    public static byte[] Export(ReportResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var pages = LayoutPages(result);
        return WriteDocument(pages);
    }

    private static List<string> LayoutPages(ReportResult result)
    {
        var pages = new List<StringBuilder>();
        var current = NewPage();
        var y = PageHeight - Margin;
        y = DrawText(current, result.Title, Margin, y, TitleSize, bold: true);
        y -= 4;
        y = DrawText(
            current,
            $"{result.From:yyyy-MM-dd} – {result.To:yyyy-MM-dd}",
            Margin,
            y,
            BodySize);
        y -= 8;

        foreach (var table in result.Tables)
        {
            var needed = LineHeight * 3;
            if (y < Margin + needed)
            {
                pages.Add(current);
                current = NewPage();
                y = PageHeight - Margin;
            }

            y = DrawText(current, table.Title, Margin, y, HeadingSize, bold: true);
            y -= 2;
            y = DrawTable(pages, ref current, table, y);
            y -= 10;
        }

        pages.Add(current);
        return pages.Select(p => p.ToString()).ToList();
    }

    private static float DrawTable(
        List<StringBuilder> pages,
        ref StringBuilder current,
        ReportTable table,
        float y)
    {
        var columnCount = Math.Max(table.Columns.Count, 1);
        var usable = PageWidth - (Margin * 2);
        var colWidth = usable / columnCount;
        y = DrawRow(pages, ref current, table.Columns.Select(c => c.Header).ToList(), colWidth, y, header: true);
        foreach (var row in table.Rows)
        {
            y = DrawRow(pages, ref current, row, colWidth, y, header: false);
        }

        foreach (var pair in table.Summary.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (y < Margin + LineHeight * 2)
            {
                pages.Add(current);
                current = NewPage();
                y = PageHeight - Margin;
            }

            y = DrawText(current, $"{pair.Key}: {pair.Value}", Margin, y, BodySize);
        }

        return y;
    }

    private static float DrawRow(
        List<StringBuilder> pages,
        ref StringBuilder current,
        IReadOnlyList<string> cells,
        float colWidth,
        float y,
        bool header)
    {
        if (y < Margin + LineHeight * 2)
        {
            pages.Add(current);
            current = NewPage();
            y = PageHeight - Margin;
        }

        var x = Margin;
        for (var i = 0; i < cells.Count; i++)
        {
            DrawText(current, Truncate(cells[i], 28), x, y, header ? BodySize : BodySize, header);
            x += colWidth;
        }

        return y - LineHeight;
    }

    private static float DrawText(StringBuilder page, string text, float x, float y, float size, bool bold = false)
    {
        var font = bold ? "/F2" : "/F1";
        page.Append(CultureInfo.InvariantCulture, $"BT {font} {size:0.##} Tf {x:0.##} {y:0.##} Td (");
        page.Append(EscapePdf(text));
        page.AppendLine(") Tj ET");
        return y - (size + 4);
    }

    private static StringBuilder NewPage() => new();

    private static string Truncate(string? value, int max)
    {
        var text = value ?? string.Empty;
        return text.Length <= max ? text : text[..(max - 1)] + "…";
    }

    private static string EscapePdf(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '(' or ')' or '\\')
            {
                builder.Append('\\');
            }

            if (ch is '\r' or '\n' or '\t')
            {
                builder.Append(' ');
                continue;
            }

            builder.Append(ch);
        }

        return builder.ToString();
    }

    private static byte[] WriteDocument(IReadOnlyList<string> pageStreams)
    {
        var objects = new List<byte[]>();
        // 1: Catalog, 2: Pages, then per page (page + content), then fonts
        objects.Add([]); // placeholder index 0 unused
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));

        var pageCount = pageStreams.Count;
        var pageObjectNumbers = new int[pageCount];
        var contentObjectNumbers = new int[pageCount];
        var next = 3;
        for (var i = 0; i < pageCount; i++)
        {
            pageObjectNumbers[i] = next++;
            contentObjectNumbers[i] = next++;
        }

        var helvetica = next++;
        var helveticaBold = next++;

        var kids = string.Join(' ', pageObjectNumbers.Select(n => $"{n} 0 R"));
        objects.Add(Encoding.ASCII.GetBytes($"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>"));

        for (var i = 0; i < pageCount; i++)
        {
            var content = Encoding.ASCII.GetBytes(pageStreams[i]);
            var pageDict = Encoding.ASCII.GetBytes(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth:0} {PageHeight:0}] " +
                $"/Resources << /Font << /F1 {helvetica} 0 R /F2 {helveticaBold} 0 R >> >> " +
                $"/Contents {contentObjectNumbers[i]} 0 R >>");
            objects.Add(pageDict);
            var stream = Encoding.ASCII.GetBytes(
                $"<< /Length {content.Length} >>\nstream\n{pageStreams[i]}endstream");
            objects.Add(stream);
        }

        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>"));

        using var output = new MemoryStream();
        output.Write("%PDF-1.4\n"u8);
        var offsets = new List<long> { 0 };
        for (var i = 1; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            var header = Encoding.ASCII.GetBytes($"{i} 0 obj\n");
            output.Write(header);
            output.Write(objects[i]);
            output.Write("\nendobj\n"u8);
        }

        var xref = output.Position;
        var xrefBuilder = new StringBuilder();
        xrefBuilder.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Count}\n");
        xrefBuilder.Append("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            xrefBuilder.Append(CultureInfo.InvariantCulture, $"{offsets[i]:0000000000} 00000 n \n");
        }

        xrefBuilder.Append(CultureInfo.InvariantCulture, $"trailer << /Size {objects.Count} /Root 1 0 R >>\n");
        xrefBuilder.Append(CultureInfo.InvariantCulture, $"startxref\n{xref}\n%%EOF\n");
        output.Write(Encoding.ASCII.GetBytes(xrefBuilder.ToString()));
        return output.ToArray();
    }
}
