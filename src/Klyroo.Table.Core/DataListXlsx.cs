using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Klyroo.Table;

/// <summary>The file an export writes.</summary>
public enum DataListExportFormat
{
    /// <summary>A CSV text file (<see cref="DataListCsv"/>): the cells as the table shows them, in the delimiter of the culture. The default.</summary>
    Csv,

    /// <summary>An Excel workbook (<see cref="DataListXlsx"/>): numbers, dates and booleans stay typed, with the format of their column, a bold header that stays in view and filter buttons.</summary>
    Xlsx,
}

/// <summary>A column of an .xlsx export.</summary>
/// <param name="Title">The header of the column.</param>
public sealed record DataListXlsxColumn(string Title)
{
    /// <summary>
    /// The .NET format string the table shows the values with (<c>N2</c>, <c>C</c>, <c>d</c>, <c>yyyy-MM-dd</c>): numbers and dates get the matching spreadsheet format in the culture of the export,
    /// and a value that is written as text (an enum, a GUID) is formatted with it. <see langword="null"/> for the default of each type (the short date of the culture for a day).
    /// </summary>
    public string? Format { get; init; }

    /// <summary>A spreadsheet number format (<c>#,##0.00 "kg"</c>) for the numbers, dates and times of the column, used as it is instead of one derived from <see cref="Format"/>.</summary>
    public string? NumberFormat { get; init; }

    /// <summary>The width of the column in characters; <see langword="null"/> sizes it to its header and its first rows.</summary>
    public double? Width { get; init; }

    /// <summary>
    /// The titles of the column groups the column belongs to, from the outermost (<c>["Contact", "Address"]</c>): the export writes one header row per level above the row of
    /// titles, with the cells of adjacent columns of the same group merged. Empty for a column outside any group.
    /// </summary>
    public IReadOnlyList<string> Groups { get; init; } = [];
}

/// <summary>How <see cref="DataListXlsx"/> writes a workbook.</summary>
public sealed record DataListXlsxOptions
{
    /// <summary>The name of the sheet (31 characters at most, without <c>[ ] : * ? / \</c>, which are removed). "Sheet1" by default.</summary>
    public string SheetName { get; init; } = "Sheet1";

    /// <summary>The culture of the formats: the currency symbol of <c>C</c>, the short date of <c>d</c>. <see langword="null"/> for the current culture; a component passes the culture of the page.</summary>
    public CultureInfo? Culture { get; init; }

    /// <summary>Writes the header row(s) (true by default), in bold.</summary>
    public bool IncludeHeader { get; init; } = true;

    /// <summary>Keeps the header in view while the sheet scrolls (true by default).</summary>
    public bool FreezeHeader { get; init; } = true;

    /// <summary>Puts filter buttons on the header row (true by default).</summary>
    public bool AutoFilter { get; init; } = true;

    /// <summary>How many of the first rows size the columns that have no <see cref="DataListXlsxColumn.Width"/> (100 by default): they are read before the sheet is written, the rest stream through.</summary>
    public int SizingRows { get; init; } = 100;
}

/// <summary>
/// A minimal, valid Office Open XML workbook (.xlsx) writer: one sheet, typed cells (numbers, booleans, dates and times with a number format, text as inline strings), a bold header that can
/// stay in view, filter buttons, column widths and merged group headers. It streams: the rows are written as they come, through a ZIP archive on the output stream, so a big export never holds
/// the rows as text, nor the file twice. Text cells are stored as strings, so a value that starts with <c>=</c> is never run as a formula.
/// </summary>
public static class DataListXlsx
{
    /// <summary>The media type of an .xlsx file.</summary>
    public const string MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>The most rows a sheet holds, the header included.</summary>
    public const int MaxRows = 1_048_576;

    /// <summary>The most columns a sheet holds.</summary>
    public const int MaxColumns = 16_384;

    // A spreadsheet keeps at most this many characters in a cell.
    private const int MaxCellText = 32_767;

    // Rows are written to the archive in batches of this many.
    private const int Batch = 256;

    /// <summary>A file name for an .xlsx export: <paramref name="name"/> without the characters Windows file names refuse, and <c>.xlsx</c>. <c>export.xlsx</c> when nothing is left.</summary>
    /// <param name="name">The name, with or without <c>.xlsx</c> (or <c>.csv</c>).</param>
    public static string FileName(string? name)
    {
        var csv = DataListCsv.FileName(name);
        var stem = csv[..^4];
        if (stem.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) stem = stem[..^5].Trim();
        return (stem.Length == 0 ? "export" : stem) + ".xlsx";
    }

    /// <summary>Writes a workbook to <paramref name="output"/> (left open).</summary>
    /// <param name="output">Where to write the file: a file, a response body, a memory stream. It does not need to seek.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows; each one has a cell per column (missing cells are empty, extra cells are ignored).</param>
    /// <param name="options">How to write it; <see langword="null"/> for the defaults.</param>
    public static void Write(Stream output, IReadOnlyList<DataListXlsxColumn> columns, IEnumerable<IReadOnlyList<DataListCellValue>> rows, DataListXlsxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        WriteAsync(output, columns, Async(rows), options).AsTask().GetAwaiter().GetResult();

        static async IAsyncEnumerable<IReadOnlyList<DataListCellValue>> Async(IEnumerable<IReadOnlyList<DataListCellValue>> rows)
        {
            foreach (var row in rows) yield return row;
            await Task.CompletedTask.ConfigureAwait(false);
        }
    }

    /// <summary>Writes a workbook to <paramref name="output"/> (left open) as the rows arrive, from a database query or a paged API.</summary>
    /// <param name="output">Where to write the file. It does not need to seek.</param>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows; each one has a cell per column (missing cells are empty, extra cells are ignored).</param>
    /// <param name="options">How to write it; <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">Stops the export; the output then holds an incomplete file.</param>
    /// <exception cref="ArgumentException">More columns than a sheet holds.</exception>
    /// <exception cref="InvalidOperationException">More rows than a sheet holds.</exception>
    public static async ValueTask WriteAsync(Stream output, IReadOnlyList<DataListXlsxColumn> columns, IAsyncEnumerable<IReadOnlyList<DataListCellValue>> rows, DataListXlsxOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        if (columns.Count > MaxColumns) throw new ArgumentException($"A sheet holds at most {MaxColumns} columns.", nameof(columns));
        options ??= new DataListXlsxOptions();
        var culture = options.Culture ?? CultureInfo.CurrentCulture;
        var styles = new Styles(columns, culture);
        var groupLevels = options.IncludeHeader ? columns.Count == 0 ? 0 : columns.Max(c => c.Groups.Count) : 0;
        var headerRows = options.IncludeHeader ? groupLevels + 1 : 0;

        var archive = await ZipArchive.CreateAsync(output, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, cancellationToken).ConfigureAwait(false);
        await using (archive.ConfigureAwait(false))
        {
            await PartAsync(archive, "[Content_Types].xml", ContentTypes, cancellationToken).ConfigureAwait(false);
            await PartAsync(archive, "_rels/.rels", RootRelations, cancellationToken).ConfigureAwait(false);
            await PartAsync(archive, "xl/_rels/workbook.xml.rels", WorkbookRelations, cancellationToken).ConfigureAwait(false);
            await PartAsync(archive, "xl/styles.xml", styles.Xml(), cancellationToken).ConfigureAwait(false);

            int lastRow;
            var entry = archive.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Optimal);
            var stream = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                var writer = new StreamWriter(stream, new UTF8Encoding(false), 1 << 16);
                await using (writer.ConfigureAwait(false))
                {
                    lastRow = await SheetAsync(writer, columns, rows, options, styles, groupLevels, headerRows, cancellationToken).ConfigureAwait(false);
                }
            }
            await PartAsync(archive, "xl/workbook.xml", Workbook(SheetName(options.SheetName), options.AutoFilter && headerRows > 0 && columns.Count > 0 ? (headerRows, lastRow, columns.Count) : null), cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<int> SheetAsync(StreamWriter writer, IReadOnlyList<DataListXlsxColumn> columns, IAsyncEnumerable<IReadOnlyList<DataListCellValue>> rows, DataListXlsxOptions options,
        Styles styles, int groupLevels, int headerRows, CancellationToken cancellationToken)
    {
        // The first rows are read before the sheet starts: the widths of the columns come before the data in the file.
        var sizing = new List<IReadOnlyList<DataListCellValue>>();
        var enumerator = rows.GetAsyncEnumerator(cancellationToken);
        await using (enumerator.ConfigureAwait(false))
        {
            var more = true;
            while (sizing.Count < Math.Max(0, options.SizingRows) && (more = await enumerator.MoveNextAsync().ConfigureAwait(false))) sizing.Add(enumerator.Current);

            var xml = new StringBuilder(1 << 14);
            xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
                .Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            if (options.FreezeHeader && headerRows > 0)
            {
                xml.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"").Append(headerRows).Append("\" topLeftCell=\"A").Append(headerRows + 1)
                    .Append("\" activePane=\"bottomLeft\" state=\"frozen\"/><selection pane=\"bottomLeft\" activeCell=\"A").Append(headerRows + 1).Append("\" sqref=\"A").Append(headerRows + 1).Append("\"/></sheetView></sheetViews>");
            }
            xml.Append("<sheetFormatPr defaultRowHeight=\"15\"/>");
            if (columns.Count > 0)
            {
                xml.Append("<cols>");
                for (var c = 0; c < columns.Count; c++)
                {
                    var width = columns[c].Width ?? AutoWidth(columns[c], c, sizing, styles.Culture);
                    xml.Append("<col min=\"").Append(c + 1).Append("\" max=\"").Append(c + 1).Append("\" width=\"")
                        .Append(Math.Clamp(width, 1, 255).ToString("0.##", CultureInfo.InvariantCulture)).Append("\" customWidth=\"1\"/>");
                }
                xml.Append("</cols>");
            }
            xml.Append("<sheetData>");

            var merges = new List<string>();
            var row = 0;
            if (headerRows > 0)
            {
                var header = HeaderGrid(columns, groupLevels, merges);
                for (var r = 0; r < headerRows; r++)
                {
                    row++;
                    xml.Append("<row r=\"").Append(row).Append("\">");
                    for (var c = 0; c < columns.Count; c++)
                    {
                        if (header[r, c] is { } title) InlineString(xml, Reference(c, row), title, Styles.Header);
                        else EmptyCell(xml, Reference(c, row), Styles.Header);
                    }
                    xml.Append("</row>");
                }
            }

            foreach (var line in sizing)
            {
                if (++row > MaxRows) throw TooManyRows();
                Row(xml, row, line, columns.Count, styles);
            }
            await writer.WriteAsync(xml, cancellationToken).ConfigureAwait(false);
            xml.Clear();
            sizing.Clear();

            while (more && await enumerator.MoveNextAsync().ConfigureAwait(false))
            {
                if (++row > MaxRows) throw TooManyRows();
                Row(xml, row, enumerator.Current, columns.Count, styles);
                if (row % Batch == 0)
                {
                    await writer.WriteAsync(xml, cancellationToken).ConfigureAwait(false);
                    xml.Clear();
                }
            }

            xml.Append("</sheetData>");
            if (options.AutoFilter && headerRows > 0 && columns.Count > 0)
            {
                xml.Append("<autoFilter ref=\"").Append(Reference(0, headerRows)).Append(':').Append(Reference(columns.Count - 1, Math.Max(row, headerRows))).Append("\"/>");
            }
            if (merges.Count > 0)
            {
                xml.Append("<mergeCells count=\"").Append(merges.Count).Append("\">");
                foreach (var merge in merges) xml.Append("<mergeCell ref=\"").Append(merge).Append("\"/>");
                xml.Append("</mergeCells>");
            }
            xml.Append("<pageMargins left=\"0.7\" right=\"0.7\" top=\"0.75\" bottom=\"0.75\" header=\"0.3\" footer=\"0.3\"/></worksheet>");
            await writer.WriteAsync(xml, cancellationToken).ConfigureAwait(false);
            return Math.Max(row, headerRows);
        }
    }

    private static InvalidOperationException TooManyRows() => new($"A sheet holds at most {MaxRows} rows, the header included.");

    // Two adjacent columns share the group of a level when they share every group down to it.
    private static bool SameGroup(DataListXlsxColumn a, DataListXlsxColumn b, int level)
    {
        if (b.Groups.Count <= level) return false;
        for (var l = 0; l <= level; l++)
        {
            if (!string.Equals(a.Groups[l], b.Groups[l], StringComparison.Ordinal)) return false;
        }
        return true;
    }

    // The text of each header cell, row by row: a group over its adjacent columns (merged), and the title of a column in the row under its last group, merged down to the row of titles.
    private static string?[,] HeaderGrid(IReadOnlyList<DataListXlsxColumn> columns, int groupLevels, List<string> merges)
    {
        var grid = new string?[groupLevels + 1, columns.Count];
        for (var level = 0; level < groupLevels; level++)
        {
            var c = 0;
            while (c < columns.Count)
            {
                var span = 1;
                if (level < columns[c].Groups.Count)
                {
                    while (c + span < columns.Count && SameGroup(columns[c], columns[c + span], level)) span++;
                    grid[level, c] = columns[c].Groups[level];
                    if (span > 1) merges.Add(Reference(c, level + 1) + ":" + Reference(c + span - 1, level + 1));
                }
                c += span;
            }
        }
        for (var c = 0; c < columns.Count; c++)
        {
            var top = Math.Min(columns[c].Groups.Count, groupLevels);
            grid[top, c] = columns[c].Title;
            if (top < groupLevels) merges.Add(Reference(c, top + 1) + ":" + Reference(c, groupLevels + 1));
        }
        return grid;
    }

    private static double AutoWidth(DataListXlsxColumn column, int index, List<IReadOnlyList<DataListCellValue>> sizing, CultureInfo culture)
    {
        var longest = column.Title.Length;
        foreach (var row in sizing)
        {
            if (index >= row.Count) continue;
            var cell = row[index];
            var length = cell.Kind switch
            {
                DataListCellKind.Text => Math.Min(cell.Text!.Length, 80),
                DataListCellKind.Number => cell.Number.ToString("#,##0.##", culture).Length + 2,
                DataListCellKind.Boolean => 5,
                DataListCellKind.Date => 11,
                DataListCellKind.DateTime => 18,
                DataListCellKind.Time => 9,
                _ => 0,
            };
            longest = Math.Max(longest, length);
        }
        return Math.Clamp(longest + 2, 8, 60);
    }

    private static void Row(StringBuilder xml, int row, IReadOnlyList<DataListCellValue> cells, int count, Styles styles)
    {
        xml.Append("<row r=\"").Append(row).Append("\">");
        for (var c = 0; c < count && c < cells.Count; c++)
        {
            var cell = cells[c];
            var reference = Reference(c, row);
            switch (cell.Kind)
            {
                case DataListCellKind.Text:
                    InlineString(xml, reference, cell.Text!, 0);
                    break;
                case DataListCellKind.Number:
                    xml.Append("<c r=\"").Append(reference).Append('"');
                    if (styles.Of(c, DataListCellKind.Number) is var numberStyle and > 0) xml.Append(" s=\"").Append(numberStyle).Append('"');
                    xml.Append("><v>").Append(cell.Number.ToString("R", CultureInfo.InvariantCulture)).Append("</v></c>");
                    break;
                case DataListCellKind.Boolean:
                    xml.Append("<c r=\"").Append(reference).Append("\" t=\"b\"><v>").Append(cell.Boolean ? '1' : '0').Append("</v></c>");
                    break;
                case DataListCellKind.Date or DataListCellKind.DateTime:
                    // A spreadsheet counts days from 1900; an earlier date is written as its text.
                    if (cell.DateTime.Year < 1900 || cell.DateTime < new DateTime(1900, 3, 1))
                    {
                        InlineString(xml, reference, cell.DateTime.ToString(cell.Kind == DataListCellKind.Date ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), 0);
                        break;
                    }
                    xml.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(styles.Of(c, cell.Kind)).Append("\"><v>")
                        .Append(cell.DateTime.ToOADate().ToString("R", CultureInfo.InvariantCulture)).Append("</v></c>");
                    break;
                case DataListCellKind.Time:
                    xml.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(styles.Of(c, DataListCellKind.Time)).Append("\"><v>")
                        .Append(cell.Time.TotalDays.ToString("R", CultureInfo.InvariantCulture)).Append("</v></c>");
                    break;
            }
        }
        xml.Append("</row>");
    }

    private static void InlineString(StringBuilder xml, string reference, string text, int style)
    {
        xml.Append("<c r=\"").Append(reference).Append('"');
        if (style > 0) xml.Append(" s=\"").Append(style).Append('"');
        xml.Append(" t=\"inlineStr\"><is><t");
        if (text.Length > 0 && (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]))) xml.Append(" xml:space=\"preserve\"");
        xml.Append('>');
        Escape(xml, text.Length > MaxCellText ? text[..MaxCellText] : text);
        xml.Append("</t></is></c>");
    }

    private static void EmptyCell(StringBuilder xml, string reference, int style) =>
        xml.Append("<c r=\"").Append(reference).Append("\" s=\"").Append(style).Append("\"/>");

    // Characters XML 1.0 does not allow (control characters, lone surrogates) are left out.
    private static void Escape(StringBuilder xml, string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            switch (ch)
            {
                case '<': xml.Append("&lt;"); break;
                case '>': xml.Append("&gt;"); break;
                case '&': xml.Append("&amp;"); break;
                case '"': xml.Append("&quot;"); break;
                case '\t' or '\n' or '\r': xml.Append(ch); break;
                default:
                    if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        xml.Append(ch).Append(text[++i]);
                    }
                    else if (ch >= 0x20 && !char.IsSurrogate(ch) && ch is not ('\uFFFE' or '\uFFFF'))
                    {
                        xml.Append(ch);
                    }
                    break;
            }
        }
    }

    /// <summary>The A1 reference of a cell: column from 0, row from 1.</summary>
    internal static string Reference(int column, int row)
    {
        Span<char> letters = stackalloc char[4];
        var at = letters.Length;
        var n = column + 1;
        while (n > 0)
        {
            var rem = (n - 1) % 26;
            letters[--at] = (char)('A' + rem);
            n = (n - 1) / 26;
        }
        return string.Concat(letters[at..], row.ToString(CultureInfo.InvariantCulture));
    }

    private static string SheetName(string? name)
    {
        var cleaned = new string([.. (name ?? "").Where(c => c is not ('[' or ']' or ':' or '*' or '?' or '/' or '\\') && !char.IsControl(c))]).Trim().Trim('\'');
        if (cleaned.Length > 31) cleaned = cleaned[..31];
        return cleaned.Length == 0 ? "Sheet1" : cleaned;
    }

    private static async Task PartAsync(ZipArchive archive, string name, string content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        var stream = await entry.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        }
    }

    private const string ContentTypes =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
        "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
        "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
        "</Types>";

    private const string RootRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
        "</Relationships>";

    private const string WorkbookRelations =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
        "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
        "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
        "</Relationships>";

    private static string Workbook(string sheetName, (int HeaderRow, int LastRow, int Columns)? filter)
    {
        var xml = new StringBuilder();
        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
            .Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">")
            .Append("<bookViews><workbookView/></bookViews><sheets><sheet name=\"");
        Escape(xml, sheetName);
        xml.Append("\" sheetId=\"1\" r:id=\"rId1\"/></sheets>");
        if (filter is { } f)
        {
            // The range of the filter buttons, as a spreadsheet application records it.
            var quoted = "'" + sheetName.Replace("'", "''", StringComparison.Ordinal) + "'";
            xml.Append("<definedNames><definedName name=\"_xlnm._FilterDatabase\" localSheetId=\"0\" hidden=\"1\">");
            Escape(xml, $"{quoted}!${Reference(0, f.HeaderRow).TrimEnd("0123456789".ToCharArray())}${f.HeaderRow}:${Reference(f.Columns - 1, f.LastRow).TrimEnd("0123456789".ToCharArray())}${f.LastRow}");
            xml.Append("</definedName></definedNames>");
        }
        xml.Append("</workbook>");
        return xml.ToString();
    }

    /// <summary>The cell styles of a workbook: the header, and for each column one style per kind of value, with the number format of the column.</summary>
    private sealed class Styles
    {
        public const int Header = 1;

        private readonly List<string> _formats = [];
        private readonly List<int> _cellFormats = [];
        private readonly int[,] _byColumn;

        public Styles(IReadOnlyList<DataListXlsxColumn> columns, CultureInfo culture)
        {
            Culture = culture;
            _byColumn = new int[columns.Count, 4];
            var styleOf = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var c = 0; c < columns.Count; c++)
            {
                var kinds = (ReadOnlySpan<DataListCellKind>)[DataListCellKind.Number, DataListCellKind.Date, DataListCellKind.DateTime, DataListCellKind.Time];
                for (var k = 0; k < kinds.Length; k++)
                {
                    var code = columns[c].NumberFormat is { Length: > 0 } own && own.Length <= 255 ? own : DataListExcelFormats.For(columns[c].Format, kinds[k], culture);
                    if (code is null)
                    {
                        _byColumn[c, k] = 0;
                        continue;
                    }
                    if (!styleOf.TryGetValue(code, out var style))
                    {
                        _formats.Add(code);
                        _cellFormats.Add(163 + _formats.Count);
                        style = _cellFormats.Count + 1;
                        styleOf[code] = style;
                    }
                    _byColumn[c, k] = style;
                }
            }
        }

        public CultureInfo Culture { get; }

        public int Of(int column, DataListCellKind kind) => _byColumn[column, kind switch
        {
            DataListCellKind.Number => 0,
            DataListCellKind.Date => 1,
            DataListCellKind.DateTime => 2,
            _ => 3,
        }];

        public string Xml()
        {
            var xml = new StringBuilder();
            xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
                .Append("<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            if (_formats.Count > 0)
            {
                xml.Append("<numFmts count=\"").Append(_formats.Count).Append("\">");
                for (var i = 0; i < _formats.Count; i++)
                {
                    xml.Append("<numFmt numFmtId=\"").Append(164 + i).Append("\" formatCode=\"");
                    Escape(xml, _formats[i]);
                    xml.Append("\"/>");
                }
                xml.Append("</numFmts>");
            }
            xml.Append("<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font></fonts>")
                .Append("<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>")
                .Append("<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>")
                .Append("<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>")
                .Append("<cellXfs count=\"").Append(2 + _cellFormats.Count).Append("\">")
                .Append("<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>")
                .Append("<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment vertical=\"center\"/></xf>");
            foreach (var id in _cellFormats)
            {
                xml.Append("<xf numFmtId=\"").Append(id).Append("\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>");
            }
            xml.Append("</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");
            return xml.ToString();
        }
    }
}
