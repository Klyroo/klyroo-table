using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Table;

/// <summary>
/// A card of the grid layout. Like <see cref="DataListRowView{TItem}"/> for the table, it builds its content again only when its row, or the <c>Revision</c> the grid gives it,
/// changes: the grid renders for every flag of the list (loading, busy, error, a ticked box) and the cards should not rebuild each time. The revision changes when the grid's
/// parent renders (so a template that reads the page's state stays current), when a new result arrives, and when the columns or the selection column change.
/// </summary>
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public sealed class DataListCardView<TItem> : ComponentBase
{
    private object? _item;
    private int _revision;
    private bool _rendered;

    /// <summary>The row.</summary>
    [Parameter] public TItem Item { get; set; } = default!;

    /// <summary>Changes when the content must be built again.</summary>
    [Parameter] public int Revision { get; set; }

    /// <summary>The classes of the card.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The key of the row, written as <c>data-key</c>.</summary>
    [Parameter] public object? Key { get; set; }

    /// <summary>The key of the group the card is in, written as <c>data-group-key</c>; <see langword="null"/> without grouping.</summary>
    [Parameter] public string? GroupKey { get; set; }

    /// <summary>The content of the card.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>How many times the card has been built; read by tests.</summary>
    internal int BuildCount { get; private set; }

    // The first render does not ask: what was built is recorded when it is built.
    /// <inheritdoc />
    protected override bool ShouldRender() => !(_rendered && ReferenceEquals(_item, Item) && _revision == Revision);

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        BuildCount++;
        _rendered = true;
        _item = Item;
        _revision = Revision;
        builder.OpenElement(0, "article");
        builder.AddAttribute(1, "class", Class);
        builder.AddAttribute(2, "data-slot", "grid-card");
        builder.AddAttribute(3, "data-key", Key);
        if (GroupKey is not null) builder.AddAttribute(4, "data-group-key", GroupKey);
        builder.AddContent(5, ChildContent);
        builder.CloseElement();
    }
}
