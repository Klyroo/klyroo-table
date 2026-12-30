using System.Globalization;
using Klyroo.Query;
using Klyroo.Table;

// Klyroo.Table.Core without a page: a tree flattened into rows, then a query exported as CSV and as an Excel workbook.
// A nightly job or an API endpoint works this way. Run it with: dotnet run --project examples/HeadlessTableExample
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// 1. A tree. Each row carries its children, and BuildTree gives one row per node, in the order a table shows them.
Employee[] staff =
[
    new("Ada", "CTO", [new("Grace", "Engineering manager", [new("Alan", "Engineer")]), new("Edsger", "Architect")]),
];
var tree = new DataListTree<Employee> { Children = e => e.Reports, DefaultExpanded = true };
var (_, nodes) = tree.BuildTree(staff);

Console.WriteLine($"Staff: {nodes.Count} rows, {nodes.Max(n => n.Depth) + 1} levels");
foreach (var node in nodes)
{
    Console.WriteLine($"{new string(' ', 2 + (node.Depth * 2))}{node.Item.Name}, {node.Item.Title}");
}

// 2. A query. The schema names what a request may search and sort, as it does for KlyDataList.
Order[] orders =
[
    new(1, "Acme", "France", 1200m, new DateOnly(2026, 11, 3)),
    new(2, "Globex", "Germany", 800m, new DateOnly(2026, 11, 9)),
    new(3, "=cmd()", "France", 450.5m, new DateOnly(2026, 12, 1)),
];
var schema = DataListSchema.For<Order>(s => s
    .RowKey(o => o.Id)
    .Search(o => o.Customer, o => o.Country)
    .Field(o => o.Total, f => f.Key("total").Sortable()));
var french = schema.ExecuteInMemory(orders, new DataListRequest(
    new DataListPaging.Offset(0, 50), [new DataListSort("total", Descending: true)], DataListFilterGroup.Empty, new DataListSearch("france"))).Items;

// 3. The CSV file. A customer named "=cmd()" is text somebody typed, so it gets an apostrophe and no spreadsheet runs it.
var csv = DataListCsv.Write(
    ["Customer", "Total", "Placed"],
    french.Select(o => (IReadOnlyList<DataListCsvCell>)
    [
        o.Customer,
        new DataListCsvCell(o.Total.ToString("0.00", CultureInfo.InvariantCulture), Trusted: true),
        new DataListCsvCell(o.Placed.ToString("O", CultureInfo.InvariantCulture), Trusted: true),
    ]),
    new DataListCsvOptions { Delimiter = ',', NewLine = DataListCsvNewLine.Lf, Utf8Bom = false });
Console.WriteLine();
Console.WriteLine("Orders of France, as CSV:");
Console.WriteLine(csv.TrimEnd());

// 4. The Excel workbook. Totals and dates are stored as values, so the sheet sorts them and adds them up.
var path = Path.Combine(Path.GetTempPath(), DataListXlsx.FileName("klyroo-orders"));
using (var file = File.Create(path))
{
    DataListXlsx.Write(
        file,
        [new("Customer"), new("Total") { Format = "N2" }, new("Placed") { Format = "yyyy-MM-dd" }],
        french.Select(o => (IReadOnlyList<DataListCellValue>)
            [DataListCellValue.FromText(o.Customer), DataListCellValue.From(o.Total), DataListCellValue.From(o.Placed)]),
        new DataListXlsxOptions { SheetName = "Orders" });
}

Console.WriteLine();
Console.WriteLine($"The same orders, as an Excel workbook: {path}");

public sealed record Employee(string Name, string Title, IReadOnlyList<Employee>? Reports = null);

public sealed record Order(int Id, string Customer, string Country, decimal Total, DateOnly Placed);
