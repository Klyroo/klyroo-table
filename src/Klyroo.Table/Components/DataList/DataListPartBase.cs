using Microsoft.AspNetCore.Components;

namespace Klyroo.Table;

/// <summary>
/// Base of the parts of a <see cref="KlyDataList{TItem}"/>: takes the cascaded <see cref="DataListContext{TItem}"/> and renders again when it changes.
/// Derive from it to write a part of your own.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public abstract class DataListPartBase<TItem> : KlyToolsComponentBase, IDisposable
{
    private DataListContext<TItem>? _subscribed;

    /// <summary>The list this part belongs to.</summary>
    [CascadingParameter] protected DataListContext<TItem> Context { get; set; } = default!;

    /// <summary>Per-instance classes for each slot.</summary>
    [Parameter] public DataListUi? Ui { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        if (Context is null)
        {
            throw new InvalidOperationException($"{GetType().Name} must be placed inside a {nameof(KlyDataList<TItem>)}.");
        }
        _subscribed = Context;
        Context.PartsChanged += OnContextChanged;
        if (RendersOnSelection) Context.SelectionChanged += OnContextChanged;
    }

    /// <summary>
    /// Whether the part renders again when only the selection changes (a ticked box, the bulk scope). True for a part written outside the library, which may show the selection;
    /// the parts of the library that do not show it say false, so that a ticked box does not render the whole list.
    /// </summary>
    internal virtual bool RendersOnSelection => true;

    private int _renderQueued;

    // Notifications that arrive before the render runs (the controller announces the start and the end of a load, the list a changed state) make one render.
    private void OnContextChanged()
    {
        if (Interlocked.Exchange(ref _renderQueued, 1) == 1) return;
        try
        {
            _ = InvokeAsync(() =>
            {
                Interlocked.Exchange(ref _renderQueued, 0);
                OnContextUpdated();
                StateHasChanged();
            });
        }
        catch (ObjectDisposedException)
        {
            // The renderer went away with the page.
        }
    }

    /// <summary>Called on the renderer's thread when the list announced a change, just before this part renders again. Override it to read the new state of the list (a part that keeps a draft of it).</summary>
    protected virtual void OnContextUpdated()
    {
    }

    /// <summary>Unsubscribes from the list.</summary>
    public virtual void Dispose()
    {
        if (_subscribed is null) return;
        _subscribed.PartsChanged -= OnContextChanged;
        if (RendersOnSelection) _subscribed.SelectionChanged -= OnContextChanged;
    }
}
