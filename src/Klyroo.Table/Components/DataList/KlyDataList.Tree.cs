using Klyroo.Query;
using Microsoft.Extensions.Logging;

namespace Klyroo.Table;

/// <summary>What the table shows under a tree row that is expanded and has no children to show yet.</summary>
internal enum DataListTreeStatus
{
    None,
    Loading,
    Error,
    Empty,
}

// The children DataListTree.LoadChildrenAsync loads: one entry per row key, kept while the list lives. Everything here runs on the renderer's thread.
public partial class KlyDataList<TItem>
{
    private sealed class LazyChildren
    {
        /// <summary>The children loaded last, <see langword="null"/> before the first load. A reload keeps them on screen until it ends.</summary>
        public IReadOnlyList<TItem>? Rows;

        /// <summary>A refresh of the list made these children old: they load again when their row is on screen and expanded.</summary>
        public bool Stale;

        /// <summary>Why the newest load failed.</summary>
        public Exception? Error;

        /// <summary>The load that runs. A load whose source is no longer this one was replaced or cancelled, and its result is dropped.</summary>
        public CancellationTokenSource? Running;
    }

    private readonly Dictionary<string, LazyChildren> _lazyChildren = new(StringComparer.Ordinal);
    // Part of what the built tree depends on: it changes with each set of children loaded or dropped.
    private int _lazyVersion;
    private int _lazyResultVersion = -1;
    // The next result comes from a refresh (the loaded children are old), or from other rows (they belong to rows that are gone).
    private bool _lazyStaleNext;
    private bool _lazyDropNext;

    private bool TreeLoadsChildren => _tableTree?.LoadChildrenAsync is not null;

    private IReadOnlyList<TItem>? LoadedChildren(string key) => _lazyChildren.TryGetValue(key, out var entry) ? entry.Rows : null;

    private void EnsureTreeHasRowKey()
    {
        if (TreeLoadsChildren && _schema is { HasRowKey: false })
        {
            throw new InvalidOperationException($"{nameof(DataListTree<TItem>)}.{nameof(DataListTree<TItem>.LoadChildrenAsync)} needs a RowKey in the schema (RowKey(e => e.Id)): the loaded children are kept by the key of their row.");
        }
    }

    internal bool IsLoadingTreeChildren(string key) => _lazyChildren.TryGetValue(key, out var entry) && entry.Running is not null;

    internal Exception? TreeChildrenError(string key) => _lazyChildren.TryGetValue(key, out var entry) ? entry.Error : null;

    // A reload of children already on screen only shows on the chevron: a line that comes and goes would move the rows.
    internal DataListTreeStatus TreeStatus(DataListTreeNode<TItem> node)
    {
        if (!_lazyChildren.TryGetValue(node.Key, out var entry)) return DataListTreeStatus.None;
        if (entry.Error is not null) return DataListTreeStatus.Error;
        if (node.Children.Count > 0) return DataListTreeStatus.None;
        return entry.Running is not null ? DataListTreeStatus.Loading : entry.Rows is not null ? DataListTreeStatus.Empty : DataListTreeStatus.None;
    }

    /// <summary>
    /// Loads the children of a tree row again with <see cref="DataListTree{TItem}.LoadChildrenAsync"/>, for example after one was added on the server. The children on screen stay until the new ones arrive; a collapsed
    /// row stays collapsed. The task ends with the load and does not throw when it fails: the row then shows the message with its button to try again. Nothing happens when the tree loads no children or no row on screen has the key.
    /// </summary>
    /// <param name="key">The key of the row (<c>RowKey</c> of the schema, as text).</param>
    public Task ReloadChildrenAsync(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return InvokeAsync(() =>
        {
            if (_disposed || !TreeLoadsChildren || !RendererInfo.IsInteractive) return Task.CompletedTask;
            var node = BuildTableTree().AllNodes.FirstOrDefault(n => n.Key == key);
            return node is null ? Task.CompletedTask : LoadTreeChildrenAsync(node);
        });
    }

    // Starts the loads the screen asks for: the rows the user expanded whose children were never loaded, or are old since a refresh. A row whose load failed waits for its button (or to be expanded again).
    private void LoadExpandedTreeChildren()
    {
        if (!TreeLoadsChildren || _disposed || !RendererInfo.IsInteractive || Controller is not { Result: not null } controller) return;
        // The rows on screen are about to be replaced by other ones: their children are not worth asking for.
        if (_lazyDropNext && controller.IsLoading) return;
        List<DataListTreeNode<TItem>>? wanted = null;
        foreach (var node in VisibleTreeNodes())
        {
            if (!IsTreeNodeExpanded(node.Key, node.Depth)) continue;
            var needed = _lazyChildren.TryGetValue(node.Key, out var entry)
                ? entry is { Running: null, Error: null } && (entry.Stale || entry.Rows is null)
                : !node.ChildrenLoaded;
            if (needed) (wanted ??= []).Add(node);
        }
        if (wanted is null) return;
        foreach (var node in wanted) _ = LoadTreeChildrenAsync(node);
    }

    private async Task LoadTreeChildrenAsync(DataListTreeNode<TItem> node)
    {
        if (_tableTree?.LoadChildrenAsync is not { } load) return;
        if (!_lazyChildren.TryGetValue(node.Key, out var entry)) _lazyChildren[node.Key] = entry = new LazyChildren();
        CancelRunning(entry);
        using var running = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        entry.Running = running;
        entry.Error = null;
        TreeChildrenChanged();

        IReadOnlyList<TItem>? rows = null;
        Exception? error = null;
        try
        {
            rows = await load(new DataListTreeLoadContext<TItem>(node.Item, node.Depth, Controller?.LoadedRequest), running.Token) ?? [];
        }
        catch (OperationCanceledException) when (running.IsCancellationRequested)
        {
            // Replaced by a newer load, or its row went away: nothing to report, as below.
        }
        catch (Exception exception)
        {
            error = exception;
        }
        // A loader that ignores its token still answers: what it says about a row that was reloaded or dropped since is old.
        if (!ReferenceEquals(entry.Running, running)) return;
        entry.Running = null;
        if (_disposed || running.IsCancellationRequested) return;

        entry.Error = error;
        if (error is not null)
        {
            Logger?.LogError(error, "The children of the row '{Key}' of a data list could not be loaded.", node.Key);
        }
        else
        {
            entry.Rows = rows;
            entry.Stale = false;
            // Children that are gone leave the selection.
            MarkSelectionStale();
        }
        TreeChildrenChanged();
        if (error is null)
        {
            ReconcileSelection();
            // A child the user had expanded before a refresh, or before its parent was collapsed.
            LoadExpandedTreeChildren();
        }
    }

    private void TreeChildrenChanged()
    {
        _lazyVersion++;
        _columnsVersion++;
        _context.NotifyChanged();
    }

    private static void CancelRunning(LazyChildren entry)
    {
        var running = entry.Running;
        // Cleared first: a loader that ends inside Cancel finds that it was replaced.
        entry.Running = null;
        running?.Cancel();
    }

    private void DropTreeChildren()
    {
        _lazyStaleNext = _lazyDropNext = false;
        if (_lazyChildren.Count == 0) return;
        var entries = _lazyChildren.Values.ToList();
        _lazyChildren.Clear();
        foreach (var entry in entries) CancelRunning(entry);
        _lazyVersion++;
        _columnsVersion++;
    }

    // Called when the controller announced a change, before the selection reads the tree.
    private void ApplyResultToTreeChildren()
    {
        var version = Controller?.ResultVersion ?? 0;
        if (version == _lazyResultVersion) return;
        _lazyResultVersion = version;
        if (_lazyDropNext)
        {
            DropTreeChildren();
            return;
        }
        var stale = _lazyStaleNext;
        _lazyStaleNext = false;
        if (_lazyChildren.Count == 0) return;
        var present = BuildTableTree().AllNodes.Select(n => n.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var (key, entry) in _lazyChildren.ToList())
        {
            var gone = !present.Contains(key);
            // A row on another page keeps the children it has; the load of one that is gone stops, and a load that started before a refresh starts again.
            if (gone || stale) CancelRunning(entry);
            if (gone && (stale || entry.Rows is null)) _lazyChildren.Remove(key);
            else if (stale)
            {
                entry.Stale = true;
                entry.Error = null;
            }
        }
        _lazyVersion++;
        _columnsVersion++;
    }

    // The loaded children among the rows UpdateRows replaces. The rows a Children function gives belong to their parent, and are replaced with it.
    private int UpdateTreeChildren(IReadOnlyCollection<TItem> items)
    {
        if (_lazyChildren.Count == 0 || _schema is not { HasRowKey: true }) return 0;
        var replacements = new Dictionary<string, TItem>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is not null && _schema.GetRowKey(item) is { Length: > 0 } key) replacements[key] = item;
        }
        var updated = 0;
        foreach (var entry in _lazyChildren.Values)
        {
            if (entry.Rows is not { } rows) continue;
            List<TItem>? copy = null;
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i] is null || !replacements.TryGetValue(_schema.GetRowKey(rows[i]), out var replacement)) continue;
                (copy ??= [.. rows])[i] = replacement;
                updated++;
            }
            if (copy is not null) entry.Rows = copy;
        }
        return updated;
    }
}
