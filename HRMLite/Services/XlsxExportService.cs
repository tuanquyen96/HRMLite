using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace HRMLite.Services;

public class XlsxExportService
{
    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace ContentTypeNs = "http://schemas.openxmlformats.org/package/2006/content-types";

    public byte[] CreateWorkbook(string sheetName, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> data)
    {
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            WriteXml(archive, "[Content_Types].xml", new XDocument(
                new XElement(ContentTypeNs + "Types",
                    new XElement(ContentTypeNs + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ContentTypeNs + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                    new XElement(ContentTypeNs + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    new XElement(ContentTypeNs + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))));

            WriteXml(archive, "_rels/.rels", new XDocument(
                new XElement(PackageRelNs + "Relationships",
                    new XElement(PackageRelNs + "Relationship", new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "xl/workbook.xml")))));

            WriteXml(archive, "xl/workbook.xml", new XDocument(
                new XElement(MainNs + "workbook", new XAttribute(XNamespace.Xmlns + "r", RelNs),
                    new XElement(MainNs + "sheets",
                        new XElement(MainNs + "sheet", new XAttribute("name", SafeSheetName(sheetName)),
                            new XAttribute("sheetId", "1"), new XAttribute(RelNs + "id", "rId1"))))));

            WriteXml(archive, "xl/_rels/workbook.xml.rels", new XDocument(
                new XElement(PackageRelNs + "Relationships",
                    new XElement(PackageRelNs + "Relationship", new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                        new XAttribute("Target", "worksheets/sheet1.xml")))));

            var rows = new List<XElement>();
            rows.Add(CreateRow(1, headers.Cast<object?>().ToArray()));
            var rowNumber = 2;
            foreach (var row in data)
            {
                rows.Add(CreateRow(rowNumber++, row));
            }

            WriteXml(archive, "xl/worksheets/sheet1.xml", new XDocument(
                new XElement(MainNs + "worksheet",
                    new XElement(MainNs + "sheetViews", new XElement(MainNs + "sheetView", new XAttribute("workbookViewId", "0"))),
                    new XElement(MainNs + "sheetFormatPr", new XAttribute("defaultRowHeight", "18")),
                    new XElement(MainNs + "sheetData", rows))));
        }
        return output.ToArray();
    }

    private static XElement CreateRow(int rowNumber, IReadOnlyList<object?> values)
    {
        var cells = new List<XElement>();
        for (var i = 0; i < values.Count; i++)
        {
            var reference = ColumnName(i + 1) + rowNumber.ToString(CultureInfo.InvariantCulture);
            var value = values[i];
            if (value == null)
            {
                cells.Add(new XElement(MainNs + "c", new XAttribute("r", reference)));
                continue;
            }

            if (value is byte or short or int or long or float or double or decimal)
            {
                cells.Add(new XElement(MainNs + "c", new XAttribute("r", reference),
                    new XElement(MainNs + "v", Convert.ToString(value, CultureInfo.InvariantCulture))));
                continue;
            }

            var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            cells.Add(new XElement(MainNs + "c", new XAttribute("r", reference), new XAttribute("t", "inlineStr"),
                new XElement(MainNs + "is", new XElement(MainNs + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text))));
        }
        return new XElement(MainNs + "row", new XAttribute("r", rowNumber), cells);
    }

    private static string ColumnName(int index)
    {
        var name = string.Empty;
        while (index > 0)
        {
            index--;
            name = (char)('A' + index % 26) + name;
            index /= 26;
        }
        return name;
    }

    private static string SafeSheetName(string name)
    {
        var cleaned = string.Concat(name.Where(c => c is not (':' or '\\' or '/' or '?' or '*' or '[' or ']')));
        return string.IsNullOrWhiteSpace(cleaned) ? "Sheet1" : cleaned[..Math.Min(31, cleaned.Length)];
    }

    private static void WriteXml(ZipArchive archive, string path, XDocument document)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        document.Save(stream);
    }
}
