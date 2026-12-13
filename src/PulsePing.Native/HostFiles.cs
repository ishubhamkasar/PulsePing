using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace PulsePingNative;

internal static class HostFiles
{
    private const string SheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string WordNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly string[] Columns = ["Host", "Interval (seconds)", "Timeout (ms)", "Paused"];
    private static readonly Regex Candidates = new(
        @"(?<![\w.])(?:[a-fA-F0-9]*:[a-fA-F0-9:.]+(?:%\d+)?|(?:[0-9]{1,3}\.){3}[0-9]{1,3})(?!\w|\.[\w.]|:[a-fA-F0-9]*:)",
        RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(500));

    internal static void Export(Stream output, HostDefinition[] hosts, string extension)
    {
        switch (extension.ToLowerInvariant())
        {
            case ".xlsx":
                WriteWorkbook(output, hosts);
                break;
            case ".txt":
                using (var writer = new StreamWriter(output, new UTF8Encoding(false), leaveOpen: true))
                {
                    writer.WriteLine(string.Join('\t', Columns));
                    foreach (var host in hosts)
                        writer.WriteLine(FormattableString.Invariant($"{host.Address}\t{host.IntervalSeconds}\t{host.TimeoutMs}\t{(host.Paused ? "Yes" : "No")}"));
                }
                break;
            default:
                JsonSerializer.Serialize(output, hosts, new JsonSerializerOptions { WriteIndented = true });
                break;
        }
    }

    private static void WriteWorkbook(Stream output, HostDefinition[] hosts)
    {
        using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        WritePart(archive, "[Content_Types].xml", """
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
            </Types>
            """);
        WritePart(archive, "_rels/.rels", """
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """);
        WritePart(archive, "xl/workbook.xml", """
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"
                xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets><sheet name="Hosts" sheetId="1" r:id="rId1"/></sheets>
            </workbook>
            """);
        WritePart(archive, "xl/_rels/workbook.xml.rels", """
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
            </Relationships>
            """);
        XNamespace ns = SheetNs;
        XElement TextCell(string value) => new(ns + "c", new XAttribute("t", "inlineStr"),
            new XElement(ns + "is", new XElement(ns + "t", value)));
        var rows = new XElement(ns + "sheetData", new XElement(ns + "row", Columns.Select(TextCell)));
        foreach (var host in hosts)
            rows.Add(new XElement(ns + "row", TextCell(host.Address),
                new XElement(ns + "c", new XElement(ns + "v", host.IntervalSeconds)),
                new XElement(ns + "c", new XElement(ns + "v", host.TimeoutMs)),
                new XElement(ns + "c", new XAttribute("t", "b"), new XElement(ns + "v", host.Paused ? 1 : 0))));
        WritePart(archive, "xl/worksheets/sheet1.xml", new XElement(ns + "worksheet", rows).ToString(SaveOptions.DisableFormatting));
    }

    private static void WritePart(ZipArchive archive, string path, string xml)
    {
        using var writer = new StreamWriter(archive.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(xml);
    }

    internal static string[] ScanAddresses(Stream input, string extension)
    {
        if (input.Length > 16 * 1024 * 1024) throw new InvalidDataException("The selected file exceeds 16 MiB.");
        IEnumerable<string> values;
        ZipArchive? archive = null;
        try
        {
            if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
            {
                using var reader = new StreamReader(input, leaveOpen: true);
                values = [reader.ReadToEnd()];
            }
            else
            {
                archive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
                if (archive.Entries.Count > 2048) throw new InvalidDataException("The Office document has too many parts.");
                values = extension.Equals(".docx", StringComparison.OrdinalIgnoreCase) ? ReadWord(archive) :
                    extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ? ReadExcel(archive) :
                    throw new InvalidDataException("Select a Word, Excel, or text file.");
            }

            var seen = new HashSet<IPAddress>();
            var result = new List<string>();
            foreach (string value in values)
            {
                foreach (Match match in Candidates.Matches(value))
                {
                    string candidate = match.Value.TrimEnd('.');
                    if (!IPAddress.TryParse(candidate, out var address)) continue;
                    if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                        !string.Equals(candidate, address.ToString(), StringComparison.Ordinal)) continue;
                    if (!seen.Add(address)) continue;
                    if (result.Count >= 64) throw new InvalidDataException("The file contains more than 64 unique IP addresses.");
                    result.Add(address.ToString());
                }
            }
            return result.ToArray();
        }
        finally { archive?.Dispose(); }
    }

    private static IEnumerable<string> ReadWord(ZipArchive archive)
    {
        if (archive.GetEntry("word/document.xml") is null) throw new InvalidDataException("The file has no Word document body.");
        XNamespace ns = WordNs;
        var parts = archive.Entries.Where(e => Regex.IsMatch(e.FullName,
            @"^word/(document|header[0-9]+|footer[0-9]+|footnotes|endnotes)\.xml$"));
        foreach (var part in ReadParts(parts))
            foreach (var paragraph in part.Descendants(ns + "p"))
                yield return string.Concat(paragraph.Descendants(ns + "t").Select(text => text.Value));
    }

    private static IEnumerable<string> ReadExcel(ZipArchive archive)
    {
        if (archive.GetEntry("xl/workbook.xml") is null) throw new InvalidDataException("The file has no Excel workbook.");
        XNamespace ns = SheetNs;
        var parts = archive.Entries.Where(e => e.FullName == "xl/sharedStrings.xml" ||
            Regex.IsMatch(e.FullName, @"^xl/worksheets/[^/]+\.xml$"))
            .OrderBy(e => e.FullName, StringComparer.Ordinal);
        string[] shared = [];
        foreach (var part in ReadParts(parts))
        {
            if (part.Root?.Name == ns + "sst")
                shared = part.Root.Elements(ns + "si").Select(TextRuns).ToArray();
            else
                foreach (var cell in part.Descendants(ns + "c"))
                {
                    string? value = cell.Element(ns + "v")?.Value;
                    yield return (string?)cell.Attribute("t") switch
                    {
                        "inlineStr" => TextRuns(cell),
                        "s" => int.TryParse(value, out int index) && index >= 0 && index < shared.Length ? shared[index] : "",
                        "str" => value ?? "",
                        _ => ""
                    };
                }
        }

        string TextRuns(XElement element) => string.Concat(element.Descendants(ns + "t").Select(text => text.Value));
    }

    private static IEnumerable<XDocument> ReadParts(IEnumerable<ZipArchiveEntry> parts)
    {
        long total = 0;
        foreach (var entry in parts)
        {
            total += entry.Length;
            if (total > 8 * 1024 * 1024) throw new InvalidDataException("The Office document expands beyond the scan limit.");
            using var stream = entry.Open();
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 8 * 1024 * 1024
            });
            yield return XDocument.Load(reader);
        }
    }
}
