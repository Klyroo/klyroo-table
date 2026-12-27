using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The .xlsx writer of Klyroo.Table.Core and the Excel export of the list.</summary>
public sealed class XlsxExportTests : TableHarness
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>The parts of a workbook, read back from its bytes.</summary>
    private sealed record Workbook(XDocument Sheet, XDocument Styles, XDocument Book, IReadOnlyList<string> Entries)
    {
        public IReadOnlyList<XElement> Rows => [.. Sheet.Descendants(Main + "row")];

        public XElement Cell(string reference) => Sheet.Descendants(Main + "c").Single(c => (string?)c.Attribute("r") == reference);

        public string? Text(string reference) => Cell(reference).Element(Main + "is")?.Element(Main + "t")?.Value;

        public string? Value(string reference) => Cell(reference).Element(Main + "v")?.Value;

        // The number format of a cell: its style, then the numFmt of that style.
        public string? NumberFormat(string reference)
        {
            var style = (int?)Cell(reference).Attribute("s") ?? 0;
            var xf = Styles.Descendants(Main + "cellXfs").Single().Elements(Main + "xf").ElementAt(style);
            var id = (int)xf.Attribute("numFmtId")!;
            return Styles.Descendants(Main + "numFmt").SingleOrDefault(n => (int)n.Attribute("numFmtId")! == id)?.Attribute("formatCode")?.Value;
        }

        public bool Bold(string reference)
        {
            var style = (int?)Cell(reference).Attribute("s") ?? 0;
            var xf = Styles.Descendants(Main + "cellXfs").Single().Elements(Main + "xf").ElementAt(style);
            var font = Styles.Descendants(Main + "fonts").Single().Elements(Main + "font").ElementAt((int)xf.Attribute("fontId")!);
            return font.Element(Main + "b") is not null;
        }
    }

    private static Workbook Open(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        XDocument Part(string name)
        {
            using var stream = zip.GetEntry(name)!.Open();
            return XDocument.Load(stream);
        }
        // Every part a reader needs is there and is well-formed XML.
        Part("[Content_Types].xml");
        Part("_rels/.rels");
        Part("xl/_rels/workbook.xml.rels");
        return new Workbook(Part("xl/worksheets/sheet1.xml"), Part("xl/styles.xml"), Part("xl/workbook.xml"), [.. zip.Entries.Select(e => e.FullName)]);
    }

    private static Workbook Write(IReadOnlyList<DataListXlsxColumn> columns, IEnumerable<DataListCellValue[]> rows, DataListXlsxOptions? options = null)
    {
        using var buffer = new MemoryStream();
        DataListXlsx.Write(buffer, columns, rows, options ?? new DataListXlsxOptions { Culture = En });
        return Open(buffer.ToArray());
    }

    [Fact]
    public void Cells_keep_their_type_and_the_format_of_their_column()
    {
        var book = Write(
            [new("Name"), new("Salary") { Format = "N2" }, new("Hired") { Format = "d" }, new("Active"), new("Seen"), new("Shift")],
            [[DataListCellValue.FromText("Ann"), DataListCellValue.FromNumber(1234.5), DataListCellValue.FromDate(new DateOnly(2024, 3, 15)), DataListCellValue.FromBoolean(true),
                DataListCellValue.FromDateTime(new DateTime(2024, 3, 15, 13, 30, 0)), DataListCellValue.FromTime(TimeSpan.FromHours(6))]]);

        Assert.Equal("Ann", book.Text("A2"));
        Assert.Equal("inlineStr", (string?)book.Cell("A2").Attribute("t"));
        Assert.Equal("1234.5", book.Value("B2"));
        Assert.Null(book.Cell("B2").Attribute("t"));
        Assert.Equal("#,##0.00", book.NumberFormat("B2"));
        Assert.Equal(new DateTime(2024, 3, 15).ToOADate().ToString(CultureInfo.InvariantCulture), book.Value("C2"));
        Assert.Equal("m/d/yyyy", book.NumberFormat("C2"));
        Assert.Equal("b", (string?)book.Cell("D2").Attribute("t"));
        Assert.Equal("1", book.Value("D2"));
        Assert.Equal(new DateTime(2024, 3, 15, 13, 30, 0).ToOADate().ToString("R", CultureInfo.InvariantCulture), book.Value("E2"));
        Assert.Equal("m/d/yyyy h:mm:ss AM/PM", book.NumberFormat("E2"));
        Assert.Equal("0.25", book.Value("F2"));
        Assert.Equal("[h]:mm:ss", book.NumberFormat("F2"));
    }

    [Fact]
    public void The_header_is_bold_frozen_and_has_filter_buttons_over_every_row()
    {
        var book = Write([new("Name"), new("Total")], [[DataListCellValue.FromText("a"), DataListCellValue.FromNumber(1)], [DataListCellValue.FromText("b"), DataListCellValue.FromNumber(2)]]);

        Assert.Equal("Name", book.Text("A1"));
        Assert.True(book.Bold("A1"));
        Assert.False(book.Bold("A2"));
        var pane = book.Sheet.Descendants(Main + "pane").Single();
        Assert.Equal("1", (string?)pane.Attribute("ySplit"));
        Assert.Equal("frozen", (string?)pane.Attribute("state"));
        Assert.Equal("A1:B3", (string?)book.Sheet.Descendants(Main + "autoFilter").Single().Attribute("ref"));
        Assert.Equal("'Sheet1'!$A$1:$B$3", book.Book.Descendants(Main + "definedName").Single().Value);
        Assert.Equal(3, book.Rows.Count);
    }

    [Fact]
    public void Text_is_escaped_never_a_formula_and_cut_to_what_a_cell_holds()
    {
        var book = Write([new("Note")], [[DataListCellValue.FromText("=HYPERLINK(\"x\") <b>&\u0001 ok")], [DataListCellValue.FromText(new string('x', 40_000))], [DataListCellValue.FromText(" padded ")]]);

        Assert.Equal("=HYPERLINK(\"x\") <b>& ok", book.Text("A2"));
        Assert.Empty(book.Sheet.Descendants(Main + "f"));
        Assert.Equal(32_767, book.Text("A3")!.Length);
        Assert.Equal(" padded ", book.Text("A4"));
    }

    [Fact]
    public void Column_widths_follow_the_given_width_or_the_header_and_the_first_rows()
    {
        var book = Write(
            [new("Id") { Width = 30 }, new("Description")],
            [[DataListCellValue.FromNumber(1), DataListCellValue.FromText(new string('w', 40))]]);

        var cols = book.Sheet.Descendants(Main + "col").ToList();
        Assert.Equal("30", (string?)cols[0].Attribute("width"));
        Assert.Equal("42", (string?)cols[1].Attribute("width"));
    }

    [Fact]
    public void Column_groups_are_header_rows_with_merged_cells()
    {
        var book = Write(
            [new("Name"), new("City") { Groups = ["Contact", "Address"] }, new("Zip") { Groups = ["Contact", "Address"] }, new("Email") { Groups = ["Contact"] }],
            [[DataListCellValue.FromText("Ann"), DataListCellValue.FromText("Paris"), DataListCellValue.FromText("75001"), DataListCellValue.FromText("a@b.c")]]);

        Assert.Equal("Contact", book.Text("B1"));
        Assert.Equal("Address", book.Text("B2"));
        Assert.Equal("Name", book.Text("A1"));
        Assert.Equal("City", book.Text("B3"));
        Assert.Equal("Email", book.Text("D2"));
        Assert.Equal("Ann", book.Text("A4"));
        var merges = book.Sheet.Descendants(Main + "mergeCell").Select(m => (string?)m.Attribute("ref")).ToList();
        Assert.Contains("B1:D1", merges);
        Assert.Contains("B2:C2", merges);
        Assert.Contains("A1:A3", merges);
        Assert.Contains("D2:D3", merges);
        Assert.Equal("3", (string?)book.Sheet.Descendants(Main + "pane").Single().Attribute("ySplit"));
        Assert.Equal("A3:D4", (string?)book.Sheet.Descendants(Main + "autoFilter").Single().Attribute("ref"));
    }

    [Fact]
    public async Task The_rows_stream_to_an_output_that_cannot_seek()
    {
        static async IAsyncEnumerable<IReadOnlyList<DataListCellValue>> Rows()
        {
            for (var i = 0; i < 2_000; i++)
            {
                await Task.Yield();
                yield return [DataListCellValue.FromNumber(i)];
            }
        }

        using var buffer = new MemoryStream();
        await DataListXlsx.WriteAsync(new ForwardOnlyStream(buffer), [new("N")], Rows(), new DataListXlsxOptions { Culture = En }, Xunit.TestContext.Current.CancellationToken);

        var book = Open(buffer.ToArray());
        Assert.Equal(2_001, book.Rows.Count);
        Assert.Equal("1999", book.Value("A2001"));
    }

    [Theory]
    [InlineData("C2", "fr-FR", "#,##0.00 \"€\";-#,##0.00 \"€\"")]
    [InlineData("C0", "en-US", "\"$\"#,##0;-\"$\"#,##0")]
    [InlineData("N0", "en-US", "#,##0")]
    [InlineData("F3", "en-US", "0.000")]
    [InlineData("P1", "en-US", "#,##0.0%")]
    [InlineData("D5", "en-US", "00000")]
    [InlineData("0.0#", "en-US", "0.0#")]
    [InlineData("X", "en-US", null)]
    [InlineData(null, "en-US", null)]
    public void A_number_format_becomes_the_spreadsheet_format_of_the_culture(string? format, string culture, string? expected) =>
        Assert.Equal(expected, DataListExcelFormats.For(format, DataListCellKind.Number, CultureInfo.GetCultureInfo(culture)));

    [Theory]
    [InlineData("d", "fr-FR", "dd/mm/yyyy")]
    [InlineData("d", "de-DE", "dd.mm.yyyy")]
    [InlineData("yyyy-MM-dd HH:mm", "en-US", "yyyy-mm-dd hh:mm")]
    [InlineData("dd MMM yyyy 'at' h:mm tt", "en-US", "dd mmm yyyy \\a\\t h:mm AM/PM")]
    [InlineData("HH:mm:ss.fff", "en-US", "hh:mm:ss.000")]
    public void A_date_format_becomes_the_spreadsheet_format_of_the_culture(string format, string culture, string expected) =>
        Assert.Equal(expected, DataListExcelFormats.For(format, DataListCellKind.DateTime, CultureInfo.GetCultureInfo(culture)));

    [Fact]
    public void Typed_values_become_typed_cells()
    {
        Assert.Equal(DataListCellKind.Number, DataListCellValue.From(12.5m).Kind);
        Assert.Equal(DataListCellKind.Number, DataListCellValue.From<int?>(3).Kind);
        Assert.Equal(DataListCellKind.Empty, DataListCellValue.From<int?>(null).Kind);
        Assert.Equal(DataListCellKind.Boolean, DataListCellValue.From(true).Kind);
        Assert.Equal(DataListCellKind.Date, DataListCellValue.From(new DateOnly(2024, 1, 2)).Kind);
        var offset = DataListCellValue.From(new DateTimeOffset(2024, 1, 2, 10, 0, 0, TimeSpan.FromHours(2)));
        Assert.Equal(new DateTime(2024, 1, 2, 10, 0, 0), offset.DateTime);
        Assert.Equal(DataListCellKind.Time, DataListCellValue.From(new TimeOnly(8, 30)).Kind);
        Assert.Equal("Monday", DataListCellValue.From(DayOfWeek.Monday, "N2").Text);
        Assert.Equal(DataListCellKind.Text, DataListCellValue.From(double.NaN).Kind);
    }

    [Theory]
    [InlineData("People: 2026/Q1", "People 2026Q1.xlsx")]
    [InlineData("report.xlsx", "report.xlsx")]
    [InlineData(null, "export.xlsx")]
    public void The_file_name_ends_in_xlsx(string? name, string expected) => Assert.Equal(expected, DataListXlsx.FileName(name));

    private DataListContext<Person>? _context;

    private IRenderedComponent<KlyDataList<Person>> MountList(Action<RenderTreeBuilder>? part = null, Action<RenderTreeBuilder>? columns = null) =>
        Mount(
            columns: columns,
            list: l => l.Add(x => x.State, PersonSchema.DefaultState with { PageSize = 2 }),
            before: b =>
            {
                b.OpenComponent<CaptureContext>(0);
                b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
                b.CloseComponent();
                part?.Invoke(b);
            });

    [Fact]
    public async Task The_list_writes_its_visible_columns_in_order_with_typed_values_and_formats()
    {
        Prepare();
        MountList(columns: b =>
        {
            var seq = 100;
            Column(b, ref seq, "name", "Name");
            Column(b, ref seq, "salary", "Salary", format: "C0");
            Column(b, ref seq, "hired", "Hired", format: "d");
            Column(b, ref seq, "team", "Team", (cb, s) => cb.AddComponentParameter(s, nameof(KlyDataListFieldColumn<Person>.Visible), false));
            b.OpenComponent<KlyDataListColumn<Person, decimal>>(seq);
            b.AddComponentParameter(seq + 1, "Property", (System.Linq.Expressions.Expression<Func<Person, decimal>>)(p => p.Salary / 12));
            b.AddComponentParameter(seq + 2, "Key", "monthly");
            b.AddComponentParameter(seq + 3, "Title", "Monthly");
            b.AddComponentParameter(seq + 4, "Format", "N1");
            b.AddComponentParameter(seq + 5, "Width", 140);
            b.CloseComponent();
        });

        using var buffer = new MemoryStream();
        await _context!.WriteXlsxAsync(buffer, _context!.ExportRows(DataListExportScope.Page), new DataListXlsxOptions { Culture = Fr }, Xunit.TestContext.Current.CancellationToken);
        var book = Open(buffer.ToArray());

        Assert.Equal(["Name", "Salary", "Hired", "Monthly"], [book.Text("A1"), book.Text("B1"), book.Text("C1"), book.Text("D1")]);
        // Sorted by name, page size 2: Alice, then Bob.
        Assert.Equal("Alice Martin", book.Text("A2"));
        Assert.Equal("Bob Chen", book.Text("A3"));
        Assert.Equal("120000", book.Value("B2"));
        Assert.Equal("#,##0 \"€\";-#,##0 \"€\"", book.NumberFormat("B2"));
        Assert.Equal(new DateTime(2024, 3, 15).ToOADate().ToString(CultureInfo.InvariantCulture), book.Value("C2"));
        Assert.Equal("dd/mm/yyyy", book.NumberFormat("C2"));
        Assert.Equal("10000", book.Value("D2"));
        Assert.Equal("#,##0.0", book.NumberFormat("D2"));
        Assert.Equal("20", (string?)book.Sheet.Descendants(Main + "col").ElementAt(3).Attribute("width"));
        Assert.Equal(3, book.Rows.Count);
    }

    [Fact]
    public async Task Without_columns_the_fields_of_the_schema_are_written_with_their_types()
    {
        Prepare();
        Mount(
            columns: _ => { },
            list: l => l.Add(x => x.State, PersonSchema.DefaultState with { PageSize = 1 }),
            before: b =>
            {
                b.OpenComponent<CaptureContext>(0);
                b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
                b.CloseComponent();
            });

        using var buffer = new MemoryStream();
        await _context!.WriteXlsxAsync(buffer, _context!.ExportRows(DataListExportScope.Page), new DataListXlsxOptions { Culture = En }, Xunit.TestContext.Current.CancellationToken);
        var book = Open(buffer.ToArray());

        Assert.Equal("Name", book.Text("A1"));
        Assert.Equal("Alice Martin", book.Text("A2"));
        Assert.Equal("120000", book.Value("C2"));
        Assert.Equal(new DateTime(2024, 3, 15).ToOADate().ToString(CultureInfo.InvariantCulture), book.Value("D2"));
        Assert.Equal("Lead", book.Text("E2"));
    }

    [Fact]
    public async Task The_export_button_writes_a_workbook_with_Format_Xlsx()
    {
        Prepare();
        DataListExportResult? received = null;
        var cut = MountList(b =>
        {
            b.OpenComponent<KlyDataListExport<Person>>(10);
            b.AddComponentParameter(11, nameof(KlyDataListExport<Person>.Scopes), (IReadOnlyList<DataListExportScope>)[DataListExportScope.All]);
            b.AddComponentParameter(12, nameof(KlyDataListExport<Person>.Format), DataListExportFormat.Xlsx);
            b.AddComponentParameter(13, nameof(KlyDataListExport<Person>.FileName), "People");
            b.AddComponentParameter(14, nameof(KlyDataListExport<Person>.OnExport), EventCallback.Factory.Create<DataListExportResult>(this, r => received = r));
            b.CloseComponent();
        });

        await cut.Find("[data-slot=export-trigger]").ClickAsync();

        Assert.NotNull(received);
        Assert.Equal(DataListExportFormat.Xlsx, received!.Format);
        Assert.Equal("People.xlsx", received.FileName);
        Assert.Equal(DataListXlsx.MimeType, received.MimeType);
        Assert.Equal(4, received.RowCount);
        Assert.Equal("", received.Content);
        using var read = received.OpenRead();
        var book = Open(received.ToBytes());
        Assert.Equal(5, book.Rows.Count);
        Assert.Equal("Sheet1", book.Book.Descendants(Main + "sheet").Single().Attribute("name")!.Value);
        Assert.Equal(received.ToBytes().Length, read.Length);
    }

    [Fact]
    public async Task The_workbook_is_downloaded_through_the_browser_module_with_its_media_type()
    {
        Prepare();
        var module = JSInterop.SetupModule("./_content/Klyroo.Table/klyroo-table-download.js");
        module.SetupVoid("downloadStream", _ => true);
        var cut = MountList(b =>
        {
            b.OpenComponent<KlyDataListExport<Person>>(10);
            b.AddComponentParameter(11, nameof(KlyDataListExport<Person>.Scopes), (IReadOnlyList<DataListExportScope>)[DataListExportScope.Page]);
            b.AddComponentParameter(12, nameof(KlyDataListExport<Person>.Format), DataListExportFormat.Xlsx);
            b.CloseComponent();
        });

        await cut.Find("[data-slot=export-trigger]").ClickAsync();

        var call = Assert.Single(module.Invocations["downloadStream"]);
        Assert.Equal("export.xlsx", call.Arguments[0]);
        Assert.IsType<DotNetStreamReference>(call.Arguments[1]);
        Assert.Equal(DataListXlsx.MimeType, call.Arguments[2]);
    }

    [Fact]
    public void A_csv_result_stays_text_and_reads_as_its_utf8_bytes()
    {
        var result = new DataListExportResult("a.csv", "é", 1, DataListExportScope.Page);
        Assert.Equal(DataListExportFormat.Csv, result.Format);
        Assert.Equal("text/csv;charset=utf-8", result.MimeType);
        using var stream = result.OpenRead();
        Assert.Equal(2, stream.Length);
    }

    /// <summary>A stream that only writes forward, like a response body.</summary>
    private sealed class ForwardOnlyStream(Stream inner) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
    }
}
