using System.Globalization;
using System.Linq.Expressions;

namespace Klyroo.Table.Maui;

/// <summary>
/// A column that shows a typed value of the row, <c>new KlyDataListColumn&lt;Order, decimal&gt; { Property = o =&gt; o.Total, Format = "C2" }</c>. The row type comes from the list and the value type from the expression.
/// It takes a <see cref="Property"/> (an expression, which also names the column) or a <see cref="Value"/> (a plain function, which needs no expression tree), not both.
/// Without a schema on the list the column describes the schema: its key is the member path in camel case (<c>name</c>, <c>department.name</c>) unless <see cref="KlyDataListColumnBase{TItem}.Key"/> says otherwise,
/// and it sorts (set <c>Sortable = false</c> to turn that off). With a schema the key must be one of its fields to sort.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
/// <typeparam name="TValue">The type of the value of the column.</typeparam>
public sealed class KlyDataListColumn<TItem, TValue> : KlyDataListColumnBase<TItem>
{
    /// <summary>Identifies <see cref="Property"/>.</summary>
    public static readonly BindableProperty PropertyProperty = BindableProperty.Create(nameof(Property), typeof(Expression<Func<TItem, TValue>>), typeof(KlyDataListColumn<TItem, TValue>), null);
    /// <summary>Identifies <see cref="Value"/>.</summary>
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(Func<TItem, TValue>), typeof(KlyDataListColumn<TItem, TValue>), null);
    /// <summary>Identifies <see cref="Template"/>.</summary>
    public static readonly BindableProperty TemplateProperty = BindableProperty.Create(nameof(Template), typeof(Func<TItem, View>), typeof(KlyDataListColumn<TItem, TValue>), null);

    private Expression<Func<TItem, TValue>>? _compiledFrom;
    private Func<TItem, TValue>? _compiled;
    private Func<TItem, bool>? _hasNull;

    /// <summary>The value of a cell as an expression, <c>o =&gt; o.Name</c>: the cell shows it, formatted with <see cref="KlyDataListColumnBase{TItem}.Format"/>. A column takes this or a <see cref="Value"/>.</summary>
    public Expression<Func<TItem, TValue>>? Property { get => (Expression<Func<TItem, TValue>>?)GetValue(PropertyProperty); set => SetValue(PropertyProperty, value); }

    /// <summary>
    /// The value of a cell as a function, <c>o =&gt; o.Quantity * o.Price</c>, in place of <see cref="Property"/>: it is called as it is, with no expression tree to build or compile. A function has no name, so give the column a
    /// <see cref="KlyDataListColumnBase{TItem}.Key"/> to sort or remember it. Without a schema on the list, a column with a key describes a field that reads this function.
    /// </summary>
    public Func<TItem, TValue>? Value { get => (Func<TItem, TValue>?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    /// <summary>Builds the cell from the row, instead of the formatted value (which still sorts and exports).</summary>
    public Func<TItem, View>? Template { get => (Func<TItem, View>?)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }

    internal override string? ResolvedKey => !string.IsNullOrEmpty(Key) ? Key : Property is null ? null : DataListSchema.DefaultFieldKey(Property);

    internal override bool DescribesField => Property is not null || (Value is not null && !string.IsNullOrEmpty(Key));

    internal override void AddImplicitField(DataListSchemaBuilder<TItem> schema) =>
        schema.Field(Property ?? ColumnReaders<TItem, TValue>.Calling(item => TryRead(item, out var value) ? value : default!), f =>
        {
            if (Key is not null) f.Key(Key);
            f.Sortable(Sortable ?? true);
        });

    internal override View? BuildTemplate(TItem item) => Template?.Invoke(item);

    internal override string? ReadText(TItem item, DataListSchema<TItem>? schema, CultureInfo culture) =>
        TryRead(item, out var value) ? TableValues.FormatValue(value, Format, culture) : null;

    internal override bool CanExport(DataListSchema<TItem>? schema) => Property is not null || Value is not null;

    internal override DataListCsvCell ReadCell(TItem item, DataListSchema<TItem>? schema, CultureInfo culture) =>
        TryRead(item, out var value)
            ? new DataListCsvCell(TableValues.FormatValue(value, Format, culture), TableValues.IsStructured(value, typeof(TValue)))
            : new DataListCsvCell(null, TableValues.IsStructured(typeof(TValue)));

    internal override Func<TItem, CultureInfo, DataListCellValue> ValueReader(DataListSchema<TItem>? schema) =>
        (item, culture) => TryRead(item, out var value) ? DataListCellValue.From(value, Format, culture) : DataListCellValue.Empty;

    internal override void Validate()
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

    // A null along the path (o.Department.Name with no department) is an empty cell, like the in-memory executor reads it.
    private bool TryRead(TItem item, out TValue value)
    {
        var property = Property;
        if (property is null)
        {
            (_compiled, _hasNull, _compiledFrom) = (Value, null, null);
        }
        else if (!ReferenceEquals(_compiledFrom, property))
        {
            (_compiled, _hasNull) = ColumnReaders<TItem, TValue>.For(property, ColumnReaders<TItem, TValue>.NullCheck);
            _compiledFrom = property;
        }
        if (_compiled is null || (_hasNull is not null && _hasNull(item)))
        {
            value = default!;
            return false;
        }
        try
        {
            value = _compiled(item);
            return true;
        }
        catch (NullReferenceException)
        {
            value = default!;
            return false;
        }
    }
}
