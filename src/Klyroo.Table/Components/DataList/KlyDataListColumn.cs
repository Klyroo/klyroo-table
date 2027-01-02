using System.Globalization;
using System.Linq.Expressions;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Table;

/// <summary>
/// A column that shows a typed value of the row, <c>&lt;KlyDataListColumn Property="@(o =&gt; o.Total)" Format="C2" /&gt;</c>. The row type comes from the list and the value type from the expression, so neither is written.
/// It takes a <see cref="Property"/> (an expression, which also names the column) or a <see cref="Value"/> (a plain function, which needs no expression tree and suits an ahead-of-time compiled app), not both.
/// Without a schema on the list the column describes the schema: its key is the member path in camel case (<c>name</c>, <c>department.name</c>) unless <see cref="KlyDataListColumnBase{TItem}.Key"/> says otherwise,
/// and it sorts (give <c>Sortable="false"</c> to turn that off). With a schema the key must be one of its fields to sort.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
/// <typeparam name="TValue">The type of the value of the column.</typeparam>
public sealed class KlyDataListColumn<TItem, TValue> : KlyDataListColumnBase<TItem>
{
    private Expression<Func<TItem, TValue>>? _compiledFrom;
    private Func<TItem, TValue>? _compiled;
    private Func<TItem, bool>? _hasNull;

    /// <summary>The value of a cell as an expression, <c>@(e =&gt; e.Name)</c>: the cell shows it, formatted with <see cref="KlyDataListColumnBase{TItem}.Format"/>. A column takes this or a <see cref="Value"/>.</summary>
    [Parameter] public Expression<Func<TItem, TValue>>? Property { get; set; }

    /// <summary>
    /// The value of a cell as a function, <c>@(o =&gt; o.Quantity * o.Price)</c>, in place of <see cref="Property"/>: it is called as it is, with no expression tree to build or compile. A function has no name, so give the column a
    /// <see cref="KlyDataListColumnBase{TItem}.Key"/> to sort, filter or remember it. Without a schema on the list, a column with a key describes a field that reads this function.
    /// </summary>
    [Parameter] public Func<TItem, TValue>? Value { get; set; }

    /// <summary>Writes an edited value to the row, <c>@((o, total) =&gt; o.Total = total)</c>. It replaces the setter derived from <see cref="Property"/>, and is the only way a column with a <see cref="Value"/> writes one.</summary>
    [Parameter] public Action<TItem, TValue>? SetValue { get; set; }

    /// <summary>The content of a cell, instead of the formatted value (which still sorts, summarizes and exports).</summary>
    [Parameter] public RenderFragment<TItem>? Template { get; set; }

    /// <summary>Custom synchronous aggregation calculator for this column in the table's summary footer (<c>&lt;tfoot&gt;</c>), receiving the rows of the active <see cref="DataListSummaryScope"/>. A numeric result stays a number (formatted with <see cref="KlyDataListColumnBase{TItem}.SummaryFormat"/>), anything else is shown as text.</summary>
    [Parameter] public Func<IReadOnlyList<TItem>, TValue>? SummaryValue { get; set; }

    /// <summary>
    /// Whether the cells of this column can be edited when the table has an <see cref="KlyDataListTable{TItem}.EditMode"/>. Without an <see cref="EditTemplate"/> the editor follows the type of the value:
    /// a text field for a string, a number field for a number, a check box for a boolean, a date picker for a <see cref="DateOnly"/> or a <see cref="DateTime"/>, a select of its names for an enum;
    /// a value of another type needs an <see cref="EditTemplate"/>. Once committed, the value is written to the row with <see cref="SetValue"/>, or when <see cref="Property"/> is a member with a setter (not <c>init</c>).
    /// </summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>Whether a given row can edit this cell (every row by default).</summary>
    [Parameter] public Func<TItem, bool>? CanEdit { get; set; }

    /// <summary>Draws the editor of a cell in place of the default one. Spread <see cref="DataListCellEditor{TItem, TValue}.Attributes"/> on the field.</summary>
    [Parameter] public RenderFragment<DataListCellEditor<TItem, TValue>>? EditTemplate { get; set; }

    /// <summary>Checks an edited value before it is committed: a message refuses it (the editor stays open and shows it), <see langword="null"/> accepts it.</summary>
    [Parameter] public Func<TItem, TValue?, string?>? ValidateEdit { get; set; }

    /// <summary>Checks an edited value asynchronously (a call to the server), after <see cref="ValidateEdit"/>: a message refuses it, <see langword="null"/> accepts it.</summary>
    [Parameter] public Func<TItem, TValue?, CancellationToken, ValueTask<string?>>? ValidateEditAsync { get; set; }

    internal override bool CanEditItem(TItem item) =>
        Editable && (EditTemplate is not null || DataListEditors.HasDefault(typeof(TValue))) && (CanEdit?.Invoke(item) ?? true);

    internal override object? ReadEditValue(TItem item) => TryRead(item, out var value) ? value : null;

    internal override RenderFragment? Editor(DataListEditCell<TItem> cell, KlyTableMessages messages, CultureInfo culture) =>
        EditTemplate is { } template ? template(new DataListCellEditor<TItem, TValue>(cell)) : DataListEditors.Default(typeof(TValue), cell, messages, culture);

    internal override async ValueTask<string?> CheckEditAsync(TItem item, object? value, CancellationToken cancellationToken)
    {
        var typed = value is TValue v ? v : default;
        if (ValidateEdit?.Invoke(item, typed) is { } error) return error;
        return ValidateEditAsync is { } check ? await check(item, typed, cancellationToken) : null;
    }

    internal override bool TryWriteEditValue(TItem item, object? value)
    {
        if (!ReferenceEquals(_setterFrom, Property))
        {
            _setter = Property is null ? null : ColumnWriters<TItem, TValue>.For(Property);
            _setterFrom = Property;
        }
        var write = SetValue ?? _setter;
        if (write is null || item is null) return false;
        if (value is null && default(TValue) is not null) return false;
        write(item, value is TValue typed ? typed : default!);
        return true;
    }

    private Expression<Func<TItem, TValue>>? _setterFrom;
    private Action<TItem, TValue>? _setter;

    internal override string? ResolvedKey => !string.IsNullOrEmpty(Key) ? Key : Property is null ? null : DataListSchema.DefaultFieldKey(Property);

    internal override RenderFragment<TItem>? CellTemplate => Template;

    internal override bool HasCustomSummary => SummaryValue is not null;

    internal override bool DescribesField => Property is not null || (Value is not null && !string.IsNullOrEmpty(Key));

    internal override void AddImplicitField(DataListSchemaBuilder<TItem> schema) =>
        schema.Field(Property ?? ColumnReaders<TItem, TValue>.Calling(item => TryRead(item, out var value) ? value : default!), f =>
        {
            if (Key is not null) f.Key(Key);
            f.Sortable(Sortable ?? true);
        });

    internal override string? ReadText(TItem item, DataListSchema<TItem>? schema, CultureInfo culture) =>
        TryRead(item, out var value) ? FormatValue(value, culture) : null;

    internal override bool CanExport(DataListSchema<TItem>? schema) => true;

    internal override DataListCsvCell ReadCell(TItem item, DataListSchema<TItem>? schema, CultureInfo culture) =>
        TryRead(item, out var value) ? new DataListCsvCell(FormatValue(value, culture), DataListNumbers.IsStructured(value)) : new DataListCsvCell(null, DataListNumbers.IsStructured<TValue>(default!));

    internal override Func<TItem, CultureInfo, DataListCellValue> ValueReader(DataListSchema<TItem>? schema) =>
        (item, culture) => TryRead(item, out var value) ? DataListCellValue.From(value, Format, culture) : DataListCellValue.Empty;

    internal override DataListSummaryValue ComputeSummary(IReadOnlyList<TItem> rows, DataListSchema<TItem>? schema, CultureInfo culture)
    {
        var format = !string.IsNullOrEmpty(SummaryFormat) ? SummaryFormat : Format;
        if (SummaryValue is not null) return DataListSummaryCalculator.FromTyped(SummaryValue(rows), format, culture);
        return DataListSummaryCalculator.Compute<TItem, TValue>(Summary, rows, TryRead, format, culture);
    }

    // A null along the path (e.Department.Name with no department) is an empty cell, like the in-memory executor reads it. A path of members is checked before it is read, so a column
    // where many rows have no department does not throw (and catch) once per row and per render; any other expression is read as written and its null caught.
    private bool TryRead(TItem item, out TValue value)
    {
        if (Property is { } property && !ReferenceEquals(_compiledFrom, property))
        {
            (_compiled, _hasNull) = ColumnReaders<TItem, TValue>.For(property, ColumnReaders<TItem, TValue>.NullCheck);
            _compiledFrom = property;
        }
        else if (Property is null)
        {
            (_compiled, _hasNull, _compiledFrom) = (Value, null, null);
        }
        if (_hasNull is not null && _hasNull(item))
        {
            value = default!;
            return false;
        }
        try
        {
            value = _compiled!(item);
            return true;
        }
        catch (NullReferenceException)
        {
            value = default!;
            return false;
        }
    }

    private protected override void Validate()
    {
        if (Property is null && Value is null)
        {
            throw new InvalidOperationException($"{nameof(KlyDataListColumn<TItem, TValue>)} needs a {nameof(Property)} or a {nameof(Value)}: use {nameof(KlyDataListFieldColumn<TItem>)} for a field of the schema or {nameof(KlyDataListTemplateColumn<TItem>)} for a template.");
        }
        if (Property is not null && Value is not null)
        {
            throw new InvalidOperationException($"{nameof(KlyDataListColumn<TItem, TValue>)} '{ResolvedTitle}' takes a {nameof(Property)} or a {nameof(Value)}, not both.");
        }
        if (Value is not null && ResolvedKey is null && (Sortable ?? false))
        {
            throw new InvalidOperationException($"{nameof(KlyDataListColumn<TItem, TValue>)} '{Title}' sorts but has no {nameof(Key)}: a {nameof(Value)} is a function and names no field.");
        }
    }
}
