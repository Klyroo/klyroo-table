using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Table;

/// <summary>
/// A header over several columns of a <see cref="KlyDataListTable{TItem}"/>: the columns placed inside it are drawn under one more header cell that spans them (<c>colspan</c>,
/// <c>scope="colgroup"</c>). Groups nest, each level of groups is a header row, and a column outside any group (or in fewer levels) spans the rows above it (<c>rowspan</c>).
/// Every body cell then names its column and its groups in its <c>headers</c> attribute, so a screen reader reads "Pay, Salary, 52 000". The columns of a group stay
/// separate columns: they sort, hide, move, pin and resize one by one, and a group whose columns are split by a move or a pin is drawn in each run of adjacent columns.
/// The groups are rows of the header in the .xlsx export too. A table without groups renders as before.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
[CascadingTypeParameter(nameof(TItem))]
public sealed class KlyDataListColumnGroup<TItem> : ComponentBase
{
    [CascadingParameter] private KlyDataListColumnGroup<TItem>? ParentGroup { get; set; }

    // The list, whose count of columns gives the group its place among its siblings.
    [CascadingParameter] private DataListContext<TItem>? Context { get; set; }

    /// <summary>The text of the header cell over the columns of the group.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The content of the header cell, in place of <see cref="Title"/> (which still names the group in the export).</summary>
    [Parameter] public RenderFragment? HeaderTemplate { get; set; }

    /// <summary>Where the header cell places its content (<see cref="DataListAlign.Center"/> by default).</summary>
    [Parameter] public DataListAlign Align { get; set; } = DataListAlign.Center;

    /// <summary>Classes added to the header cell of the group.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The columns of the group, and groups nested in it.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>The group this one is nested in.</summary>
    internal KlyDataListColumnGroup<TItem>? Parent => ParentGroup;

    private int[]? _position;
    private int _children;

    /// <summary>
    /// The place of the group among the columns and groups of the table, taken when it is first set up, in the order of the markup; its columns and inner groups are placed
    /// inside it. Its columns register when it renders, after the columns that follow it in the markup, so they cannot take their place from the order they register in.
    /// </summary>
    internal IReadOnlyList<int> Position => _position ??= ParentGroup is { } parent ? [.. parent.Position, parent.NextChildIndex()] : [Context?.NextColumnIndex() ?? 0];

    /// <summary>The place of the next column or group inside this group.</summary>
    internal int NextChildIndex() => _children++;

    /// <inheritdoc />
    protected override void OnParametersSet() => _ = Position;

    /// <summary>The groups of a column, from the outermost to <paramref name="innermost"/>; empty for a column outside any group.</summary>
    internal static IReadOnlyList<KlyDataListColumnGroup<TItem>> Chain(KlyDataListColumnGroup<TItem>? innermost)
    {
        if (innermost is null) return [];
        var chain = new List<KlyDataListColumnGroup<TItem>>();
        for (var group = innermost; group is not null && chain.Count < 16; group = group.Parent) chain.Add(group);
        chain.Reverse();
        return chain;
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<CascadingValue<KlyDataListColumnGroup<TItem>>>(0);
        builder.AddComponentParameter(1, nameof(CascadingValue<KlyDataListColumnGroup<TItem>>.Value), this);
        builder.AddComponentParameter(2, nameof(CascadingValue<KlyDataListColumnGroup<TItem>>.IsFixed), true);
        builder.AddComponentParameter(3, nameof(CascadingValue<KlyDataListColumnGroup<TItem>>.ChildContent), ChildContent);
        builder.CloseComponent();
    }
}
