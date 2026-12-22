using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Table;

/// <summary>
/// A column that shows a typed value of the row, <c>&lt;KlyDataListColumn Property="@(o =&gt; o.Total)" Format="C2" /&gt;</c>. The row type comes from the list and the value type from the expression, so neither is written.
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

    /// <summary>The value of a cell as an expression, <c>@(e =&gt; e.Name)</c>: the cell shows it, formatted with <see cref="KlyDataListColumnBase{TItem}.Format"/>.</summary>
    [Parameter, EditorRequired] public Expression<Func<TItem, TValue>> Property { get; set; } = default!;

    /// <summary>The content of a cell, instead of the formatted value (which still sorts, summarizes and exports).</summary>
    [Parameter] public RenderFragment<TItem>? Template { get; set; }

    /// <summary>Custom synchronous aggregation calculator for this column in the table's summary footer (<c>&lt;tfoot&gt;</c>), receiving the rows of the active <see cref="DataListSummaryScope"/>. A numeric result stays a number (formatted with <see cref="KlyDataListColumnBase{TItem}.SummaryFormat"/>), anything else is shown as text.</summary>
    [Parameter] public Func<IReadOnlyList<TItem>, TValue>? SummaryValue { get; set; }

    /// <summary>
    /// Whether the cells of this column can be edited when the table has an <see cref="KlyDataListTable{TItem}.EditMode"/>. Without an <see cref="EditTemplate"/> the editor follows the type of the value:
    /// a text field for a string, a number field for a number, a check box for a boolean, a date picker for a <see cref="DateOnly"/> or a <see cref="DateTime"/>, a select of its names for an enum;
    /// a value of another type needs an <see cref="EditTemplate"/>. Once committed, the value is written to the row when <see cref="Property"/> is a member with a setter (not <c>init</c>).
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

    internal override RenderFragment? Editor(DataListEditCell<TItem> cell, KlyToolsMessages messages, CultureInfo culture) =>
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
            _setter = ColumnWriters<TItem, TValue>.For(Property);
            _setterFrom = Property;
        }
        if (_setter is null || item is null) return false;
        if (value is null && default(TValue) is not null) return false;
        _setter(item, value is TValue typed ? typed : default!);
        return true;
    }

    private Expression<Func<TItem, TValue>>? _setterFrom;
    private Action<TItem, TValue>? _setter;

    internal override string? ResolvedKey => !string.IsNullOrEmpty(Key) ? Key : Property is null ? null : DataListSchema.DefaultFieldKey(Property);

    internal override RenderFragment<TItem>? CellTemplate => Template;

    internal override bool HasCustomSummary => SummaryValue is not null;

    internal override bool DescribesField => Property is not null;

    internal override void AddImplicitField(DataListSchemaBuilder<TItem> schema) =>
        schema.Field(Property, f =>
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
        if (!ReferenceEquals(_compiledFrom, Property))
        {
            (_compiled, _hasNull) = ColumnReaders<TItem, TValue>.For(Property, CompileNullCheck);
            _compiledFrom = Property;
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

    // For a chain of members from the row (e => e.Department.Manager.Name): whether the row or a link before the last member is null. Null for any other expression.
    private static Func<TItem, bool>? CompileNullCheck(Expression<Func<TItem, TValue>> property)
    {
        var body = property.Body;
        while (body is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert) body = convert.Operand;
        var links = new List<Expression>();
        while (body is MemberExpression { Expression: { } owner })
        {
            links.Add(owner);
            body = owner;
        }
        if (links.Count == 0 || body != property.Parameters[0]) return null;
        Expression? test = null;
        // From the row outwards, so that each link is read only once the one before it is known not to be null.
        for (var i = links.Count - 1; i >= 0; i--)
        {
            var link = links[i];
            Expression? isNull = !link.Type.IsValueType
                ? Expression.ReferenceEqual(link, Expression.Constant(null, link.Type))
                : Nullable.GetUnderlyingType(link.Type) is not null ? Expression.Equal(link, Expression.Constant(null, link.Type)) : null;
            if (isNull is not null) test = test is null ? isNull : Expression.OrElse(test, isNull);
        }
        return test is null ? null : Expression.Lambda<Func<TItem, bool>>(test, property.Parameters).Compile();
    }

    private protected override void Validate()
    {
        if (Property is null)
        {
            throw new InvalidOperationException($"{nameof(KlyDataListColumn<TItem, TValue>)} needs a {nameof(Property)}: use {nameof(KlyDataListFieldColumn<TItem>)} for a field of the schema or {nameof(KlyDataListTemplateColumn<TItem>)} for a template.");
        }
    }
}

/// <summary>
/// The compiled readers of the <c>Property</c> expressions that are a chain of members from the row (<c>e =&gt; e.Department.Name</c>), shared by every column with the same chain.
/// A lambda in markup is a new expression object at every render of the parent, so each render compiled the reader and the null check of every column again (a few hundred
/// microseconds each). A chain of members reads the same thing whatever object holds it; any other expression (a call, a captured variable, arithmetic) may not, and is compiled as
/// before. The cache holds one entry per distinct chain the app uses.
/// </summary>
internal static class ColumnReaders<TItem, TValue>
{
    private static readonly ConcurrentDictionary<MemberChain, (Func<TItem, TValue> Read, Func<TItem, bool>? HasNull)> Cache = new();

    public static (Func<TItem, TValue> Read, Func<TItem, bool>? HasNull) For(Expression<Func<TItem, TValue>> property, Func<Expression<Func<TItem, TValue>>, Func<TItem, bool>?> nullCheck)
    {
        if (MemberChain.Of(property) is not { } chain) return (property.Compile(), nullCheck(property));
        return Cache.GetOrAdd(chain, static (_, state) => (state.Property.Compile(), state.NullCheck(state.Property)), (Property: property, NullCheck: nullCheck));
    }

    internal static int Count => Cache.Count;
}

/// <summary>
/// The setters of the <c>Property</c> expressions that end with a writable member (a property with a public <c>set</c>, not <c>init</c>, or a field that is not read-only) on a chain of members from the row
/// (<c>e =&gt; e.Address.City</c>): what an edited cell writes. Null for any other expression, or a row type that is a struct (a copy would be written).
/// </summary>
internal static class ColumnWriters<TItem, TValue>
{
    private static readonly ConcurrentDictionary<MemberChain, Action<TItem, TValue>?> Cache = new();

    public static Action<TItem, TValue>? For(Expression<Func<TItem, TValue>> property)
    {
        if (typeof(TItem).IsValueType || MemberChain.Of(property) is not { } chain) return null;
        return Cache.GetOrAdd(chain, static (_, p) => Compile(p), property);
    }

    private static Action<TItem, TValue>? Compile(Expression<Func<TItem, TValue>> property)
    {
        if (property.Body is not MemberExpression { Expression: { } owner } member || owner.Type.IsValueType && owner != property.Parameters[0]) return null;
        var writable = member.Member switch
        {
            System.Reflection.PropertyInfo p => p.SetMethod is { IsPublic: true } set
                && !set.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit)),
            System.Reflection.FieldInfo f => !f.IsInitOnly && !f.IsLiteral,
            _ => false,
        };
        if (!writable) return null;
        var value = Expression.Parameter(typeof(TValue), "value");
        return Expression.Lambda<Action<TItem, TValue>>(Expression.Assign(member, value), property.Parameters[0], value).Compile();
    }
}

/// <summary>The members (and plain conversions) an expression reads from its parameter, from the outside in; equal for two expressions that read the same chain.</summary>
internal sealed class MemberChain : IEquatable<MemberChain>
{
    private readonly object[] _links;
    private readonly int _hash;

    private MemberChain(object[] links)
    {
        _links = links;
        var hash = new HashCode();
        foreach (var link in links) hash.Add(link);
        _hash = hash.ToHashCode();
    }

    /// <summary>The chain of <paramref name="lambda"/>, or null when its body is not members of its only parameter (with conversions that call no operator).</summary>
    public static MemberChain? Of(LambdaExpression lambda)
    {
        if (lambda.Parameters.Count != 1) return null;
        var links = new List<object> { lambda.Parameters[0].Type, lambda.ReturnType };
        var body = lambda.Body;
        while (true)
        {
            switch (body)
            {
                case MemberExpression { Expression: { } owner } member:
                    links.Add(member.Member);
                    body = owner;
                    continue;
                case UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked, Method: null } convert:
                    links.Add(convert.NodeType);
                    links.Add(convert.Type);
                    body = convert.Operand;
                    continue;
            }
            break;
        }
        return body == lambda.Parameters[0] && links.Count > 2 ? new MemberChain([.. links]) : null;
    }

    public bool Equals(MemberChain? other) => other is not null && _hash == other._hash && _links.AsSpan().SequenceEqual(other._links);

    public override bool Equals(object? obj) => Equals(obj as MemberChain);

    public override int GetHashCode() => _hash;
}
