using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using MyApi.Models;

namespace MyApi.Services;

public interface IReportRenderer
{
    (byte[] Bytes, string ContentType, string Extension) RenderGovernorateReport(
        IReadOnlyList<GovernoratePerformance> rows,
        string format,
        string reportTitle);
}

/// <summary>
/// Pure .NET 11 zero-dependency renderer supporting CSV, minimal valid PDF 1.4,
/// and standards-compliant OOXML XLSX workbooks.
/// </summary>
public sealed class ReportRenderer : IReportRenderer
{
    private static readonly string[] Headers =
    [
        "governorate_id", "code", "name", "registered_participants",
        "active_participants", "books_submitted_total", "winners_count", "total_prizes_egp"
    ];

    public (byte[] Bytes, string ContentType, string Extension) RenderGovernorateReport(
        IReadOnlyList<GovernoratePerformance> rows,
        string format,
        string reportTitle)
    {
        return format.Trim().ToLowerInvariant() switch
        {
            "csv" => (RenderCsv(rows), "text/csv; charset=utf-8", "csv"),
            "pdf" => (RenderPdf(rows, reportTitle), "application/pdf", "pdf"),
            "xlsx" => (RenderXlsx(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xlsx"),
            _ => throw new InvalidOperationException($"Unsupported export format '{format}'. Use 'csv', 'pdf', or 'xlsx'.")
        };
    }

    private static byte[] RenderCsv(IReadOnlyList<GovernoratePerformance> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', Headers));
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(',',
                r.GovernorateId,
                EscapeCsv(r.Code),
                EscapeCsv(r.Name),
                r.RegisteredParticipants,
                r.ActiveParticipants,
                r.BooksSubmittedTotal,
                r.WinnersCount,
                r.TotalPrizesEgp));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static byte[] RenderPdf(IReadOnlyList<GovernoratePerformance> rows, string title)
    {
        var lines = new List<string>
        {
            ToPdfAscii($"NRP Egypt Report: {title}"),
            $"Generated UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}",
            "ID | Code | Name | Registered | Active | Books | Winners | Prizes(EGP)",
            new string('-', 88)
        };

        foreach (var r in rows.Take(40))
        {
            lines.Add(ToPdfAscii(
                $"{r.GovernorateId} | {r.Code} | {r.Name} | {r.RegisteredParticipants} | {r.ActiveParticipants} | {r.BooksSubmittedTotal} | {r.WinnersCount} | {r.TotalPrizesEgp}"));
        }
        if (rows.Count > 40)
            lines.Add($"... ({rows.Count - 40} additional row(s) omitted; use CSV/XLSX for full dataset)");

        var contentBuilder = new StringBuilder();
        contentBuilder.Append("BT\n/F1 10 Tf\n40 760 Td\n14 TL\n");
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0) contentBuilder.Append("T*\n");
            contentBuilder.Append('(').Append(EscapePdfString(lines[i])).Append(") Tj\n");
        }
        contentBuilder.Append("ET\n");
        var contentBytes = Encoding.ASCII.GetBytes(contentBuilder.ToString());

        using var ms = new MemoryStream();
        var offsets = new List<long> { 0 };

        void WriteAscii(string s) => ms.Write(Encoding.ASCII.GetBytes(s));
        void StartObj(int id)
        {
            offsets.Add(ms.Position);
            WriteAscii($"{id} 0 obj\n");
        }

        WriteAscii("%PDF-1.4\n");
        StartObj(1); WriteAscii("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        StartObj(2); WriteAscii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        StartObj(3); WriteAscii("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>\nendobj\n");
        StartObj(4); WriteAscii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");
        StartObj(5);
        WriteAscii($"<< /Length {contentBytes.Length} >>\nstream\n");
        ms.Write(contentBytes);
        WriteAscii("endstream\nendobj\n");

        var xrefPos = ms.Position;
        WriteAscii($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
            WriteAscii($"{offsets[i]:D10} 00000 n \n");

        WriteAscii($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        return ms.ToArray();
    }

    private static byte[] RenderXlsx(IReadOnlyList<GovernoratePerformance> rows)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(zip, "[Content_Types].xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                </Types>
                """);

            WriteZipEntry(zip, "_rels/.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);

            WriteZipEntry(zip, "xl/workbook.xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                          xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets>
                    <sheet name="Report" sheetId="1" r:id="rId1"/>
                  </sheets>
                </workbook>
                """);

            WriteZipEntry(zip, "xl/_rels/workbook.xml.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                </Relationships>
                """);

            var sheet = new StringBuilder();
            sheet.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");
            AppendRow(sheet, 1, Headers);
            var rowNum = 2;
            foreach (var r in rows)
            {
                AppendRow(sheet, rowNum++,
                    [
                        r.GovernorateId, r.Code, r.Name, r.RegisteredParticipants,
                        r.ActiveParticipants, r.BooksSubmittedTotal, r.WinnersCount, r.TotalPrizesEgp
                    ]);
            }
            sheet.Append("</sheetData></worksheet>");
            WriteZipEntry(zip, "xl/worksheets/sheet1.xml", sheet.ToString());
        }
        return ms.ToArray();
    }

    private static void WriteZipEntry(ZipArchive zip, string path, string xml)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(xml);
    }

    private static void AppendRow(StringBuilder sb, int rowIndex, IReadOnlyList<object> values)
    {
        sb.Append($"<row r=\"{rowIndex}\">");
        for (var i = 0; i < values.Count; i++)
        {
            var col = (char)('A' + i);
            var v = values[i];
            if (v is int or long or double or decimal)
                sb.Append($"<c r=\"{col}{rowIndex}\"><v>{Convert.ToString(v, CultureInfo.InvariantCulture)}</v></c>");
            else
                sb.Append($"<c r=\"{col}{rowIndex}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(v?.ToString() ?? string.Empty)}</t></is></c>");
        }
        sb.Append("</row>");
    }

    private static string EscapeCsv(string v) => $"\"{v.Replace("\"", "\"\"")}\"";

    private static string ToPdfAscii(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
            sb.Append(ch >= 32 && ch <= 126 ? ch : '?');
        return sb.ToString();
    }

    private static string EscapePdfString(string s)
        => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
