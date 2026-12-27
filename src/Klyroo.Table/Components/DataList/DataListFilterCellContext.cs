using Klyroo.Query;

namespace Klyroo.Table;

/// <summary>
/// What a <see cref="KlyDataListColumnBase{TItem}.FilterTemplate"/> gets to draw the field of its column in the filter row of the table (<see cref="KlyDataListTable{TItem}.FilterRow"/>).
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListFilterCellContext<TItem>
{
    private readonly Action<FilterRule?> _apply;

    internal DataListFilterCellContext(DataListContext<TItem> list, string key, string label, DataListFilter filter, FilterRule? rule, Action<FilterRule?> apply)
    {
        List = list;
        Key = key;
        Label = label;
        Filter = filter;
        Rule = rule;
        _apply = apply;
    }

    /// <summary>The list.</summary>
    public DataListContext<TItem> List { get; }

    /// <summary>The key of the filter (the key of the column).</summary>
    public string Key { get; }

    /// <summary>The name of the filter, for the accessible name of the field ("Value for {0}").</summary>
    public string Label { get; }

    /// <summary>The filter the schema declares for the key.</summary>
    public DataListFilter Filter { get; }

    /// <summary>The rule of the filter in the state of the list, or <see langword="null"/> while it filters nothing.</summary>
    public FilterRule? Rule { get; }

    /// <summary>Sets the rule of the filter (<see langword="null"/> takes it off): the list goes back to its first page and the URL is replaced, not pushed, as a field typed in does.</summary>
    /// <param name="rule">The new rule. Its key should be <see cref="Key"/>.</param>
    public void Apply(FilterRule? rule) => _apply(rule);
}
