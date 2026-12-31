using System.Globalization;
using Klyroo.Query;

namespace Klyroo.Table;

public sealed partial class DataListContext<TItem>
{
    /// <summary>
    /// Whether the list holds every row its query matches (a list of rows in memory, <c>Items</c>), so that <see cref="ExportRows"/> can return them for <see cref="DataListExportScope.All"/>.
    /// A list over a provider or a queryable does not: export those rows from the request in <see cref="AllResultsRequest"/>.
    /// </summary>
    public bool HoldsAllRows => _owner.HoldsAllRows;

    /// <summary>
    /// The rows an export takes: <see cref="Rows"/> for <see cref="DataListExportScope.Page"/>, the ticked rows for <see cref="DataListExportScope.Selection"/>, and for
    /// <see cref="DataListExportScope.All"/> every row the search and the filters match when <see cref="HoldsAllRows"/> (empty otherwise).
    /// </summary>
    /// <param name="scope">Which rows.</param>
    public IReadOnlyList<TItem> ExportRows(DataListExportScope scope) => scope switch
    {
        DataListExportScope.Selection => [.. SelectedItems],
        DataListExportScope.All => HoldsAllRows ? CreateActionContext(DataListActionScope.All, resolveAll: true, LifetimeToken).SelectedItems : [],
        _ => Rows,
    };

    /// <summary>
    /// The columns an export writes: the visible columns of the table in the order the user sees them (pinned ones first and last, hidden ones left out), without the columns that only have a template
    /// (they have no value to write), or without any declared column the fields of the schema that are not collections. Each has the title of the header.
    /// </summary>
    public IReadOnlyList<string> ExportHeaders() => [.. ExportColumns().Select(c => c.Title)];

    /// <summary>
    /// Writes <paramref name="rows"/> as CSV: one cell per <see cref="ExportHeaders"/> entry, formatted like the table shows it (the <c>Format</c> of the column, the culture of the file). A cell that is
    /// text is protected against formula injection (see <see cref="DataListCsvOptions.ProtectFormulas"/>); numbers and dates are not, so a negative number stays a number.
    /// </summary>
    /// <param name="rows">The rows to write.</param>
    /// <param name="options">How to write the file. Its culture defaults to the current culture; a component passes the culture of the page.</param>
    public string ToCsv(IEnumerable<TItem> rows, DataListCsvOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        options ??= new DataListCsvOptions();
        var culture = options.Culture ?? CultureInfo.CurrentCulture;
        var columns = ExportColumns();
        var lines = rows.Select(item => (IReadOnlyList<DataListCsvCell>)[.. columns.Select(c => c.Cell(item, culture))]);
        return DataListCsv.Write([.. columns.Select(c => c.Title)], lines, options with { Culture = culture });
    }

    /// <summary>
    /// Writes the rows of <paramref name="scope"/> as CSV, see <see cref="ExportRows"/> and <see cref="ToCsv"/>. For <see cref="DataListExportScope.All"/> over a provider or a queryable, load the
    /// rows from <see cref="AllResultsRequest"/> and pass them to <see cref="ToCsv"/>.
    /// </summary>
    /// <param name="scope">Which rows.</param>
    /// <param name="options">How to write the file.</param>
    public string ExportCsv(DataListExportScope scope, DataListCsvOptions? options = null) => ToCsv(ExportRows(scope), options);

    /// <summary>
    /// Writes <paramref name="rows"/> as an Excel workbook (.xlsx) to <paramref name="output"/>: the columns of <see cref="ExportHeaders"/> in the same order, numbers, dates and booleans kept typed
    /// with the spreadsheet format that matches the <c>Format</c> of their column, text as the table shows it, a bold header that stays in view and filter buttons. The rows stream through: pass the
    /// rows of <see cref="ExportRows"/>, or the rows your source returns for <see cref="AllResultsRequest"/>.
    /// </summary>
    /// <param name="output">Where to write the file (left open). It does not need to seek.</param>
    /// <param name="rows">The rows to write.</param>
    /// <param name="options">How to write the workbook. Its culture defaults to the current culture; a component passes the culture of the page.</param>
    /// <param name="cancellationToken">Stops the export.</param>
    public ValueTask WriteXlsxAsync(Stream output, IEnumerable<TItem> rows, DataListXlsxOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return WriteXlsxAsync(output, AsAsync(rows), options, cancellationToken);

        static async IAsyncEnumerable<TItem> AsAsync(IEnumerable<TItem> rows)
        {
            foreach (var row in rows) yield return row;
            await Task.CompletedTask.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Writes rows as an Excel workbook (.xlsx) as they arrive, from a database query (<c>AsAsyncEnumerable()</c>) or a paged API: see <see cref="WriteXlsxAsync(Stream, IEnumerable{TItem}, DataListXlsxOptions?, CancellationToken)"/>.
    /// </summary>
    /// <param name="output">Where to write the file (left open). It does not need to seek.</param>
    /// <param name="rows">The rows to write.</param>
    /// <param name="options">How to write the workbook.</param>
    /// <param name="cancellationToken">Stops the export.</param>
    public ValueTask WriteXlsxAsync(Stream output, IAsyncEnumerable<TItem> rows, DataListXlsxOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(rows);
        options ??= new DataListXlsxOptions();
        var culture = options.Culture ?? CultureInfo.CurrentCulture;
        var columns = ExportColumns();
        var readers = columns.Select(c => c.Value()).ToArray();
        var cells = Cells(rows, readers, culture, cancellationToken);
        return DataListXlsx.WriteAsync(output, [.. columns.Select(c => c.Xlsx)], cells, options with { Culture = culture }, cancellationToken);

        static async IAsyncEnumerable<IReadOnlyList<DataListCellValue>> Cells(IAsyncEnumerable<TItem> rows, Func<TItem, CultureInfo, DataListCellValue>[] readers, CultureInfo culture,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in rows.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                var line = new DataListCellValue[readers.Length];
                for (var i = 0; i < readers.Length; i++) line[i] = readers[i](item, culture);
                yield return line;
            }
        }
    }

    // The titles of the groups of a column (KlyDataListColumnGroup), from the outermost: the rows of the header of an .xlsx export.
    private static IReadOnlyList<string> GroupTitles(KlyDataListColumnBase<TItem> column) => column.Groups is { Count: > 0 } groups ? [.. groups.Select(g => g.Title)] : [];

    private sealed record ExportColumn(string Title, Func<TItem, CultureInfo, DataListCsvCell> Cell, Func<Func<TItem, CultureInfo, DataListCellValue>> Value, DataListXlsxColumn Xlsx);

    private List<ExportColumn> ExportColumns()
    {
        var schema = Schema;
        if (Columns.Count > 0)
        {
            // A column exports what it reads: its Property or Field, or for a column that only has a template the schema field its key names. The Format of the column applies in every case.
            return [.. _owner.TableColumns()
                .Where(c => c.CanExport(schema))
                .Select(c => new ExportColumn(c.ResolvedTitle, (item, culture) => c.ReadCell(item, schema, culture), () => c.ValueReader(schema),
                    new DataListXlsxColumn(c.ResolvedTitle) { Format = c.Format, Width = EffectiveColumnWidth(c) is { } px ? Math.Round(px / 7.0, 1) : null, Groups = GroupTitles(c) }))];
        }
        if (schema is null) return [];
        return [.. schema.FieldInfos.Where(f => !f.IsCollection).Select(f => new ExportColumn(DataListText.Humanize(f.Key), (item, culture) =>
        {
            return new DataListCsvCell(schema.Rows.FormatField(item, f.Key, null, culture), schema.Rows.HasStructuredValueFor(item, f.Key));
        }, () => new DataListFieldValueReader<TItem>(schema, f.Key, null).Read, new DataListXlsxColumn(DataListText.Humanize(f.Key))))];
    }
}
