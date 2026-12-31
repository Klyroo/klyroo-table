namespace Klyroo.Table;

/// <summary>
/// The rows ticked in a data list, by row key. The rows themselves are kept too (a bulk action wants them, and a row ticked on another page is no longer in the list's rows); a key the
/// parent gave through <c>SelectedKeys</c> has no row until a load finds it. A plain class so the rules are tested without a renderer.
/// </summary>
internal sealed class DataListSelection<TItem>
{
    // The entries in the order they were ticked: a Dictionary alone does not keep it (a key added after a removal takes the free slot, so it is listed where the removed one was),
    // and an ordered dictionary removes in O(n). The linked list keeps the order with O(1) adds and removes; the dictionary finds a key's node.
    private readonly Dictionary<string, LinkedListNode<(string Key, Entry Entry)>> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<(string Key, Entry Entry)> _order = new();

    private readonly record struct Entry(TItem? Item, bool Known);

    public int Count => _entries.Count;

    public bool Contains(string key) => _entries.ContainsKey(key);

    /// <summary>The keys, in the order they were ticked.</summary>
    public IReadOnlyCollection<string> Keys => [.. _order.Select(n => n.Key)];

    /// <summary>The rows that are known, in the order they were ticked.</summary>
    public IReadOnlyList<TItem> Items() => [.. _order.Where(n => n.Entry.Known).Select(n => n.Entry.Item!)];

    private bool TryGet(string key, out Entry entry)
    {
        if (_entries.TryGetValue(key, out var node))
        {
            entry = node.Value.Entry;
            return true;
        }
        entry = default;
        return false;
    }

    // Adds a key at the end, or updates it where it is.
    private void Put(string key, Entry entry)
    {
        if (_entries.TryGetValue(key, out var node)) node.Value = (key, entry);
        else _entries[key] = _order.AddLast((key, entry));
    }

    private bool Drop(string key)
    {
        if (!_entries.Remove(key, out var node)) return false;
        _order.Remove(node);
        return true;
    }

    /// <summary>Ticks or unticks one row; whether anything changed.</summary>
    public bool Set(string key, TItem item, bool selected)
    {
        if (!selected) return Drop(key);
        if (TryGet(key, out var existing) && existing.Known)
        {
            Put(key, new Entry(item, true));
            return false;
        }
        Put(key, new Entry(item, true));
        return true;
    }

    /// <summary>Ticks or unticks many rows; whether anything changed.</summary>
    public bool SetMany(IEnumerable<KeyValuePair<string, TItem>> rows, bool selected)
    {
        var changed = false;
        foreach (var (key, item) in rows) changed |= Set(key, item, selected);
        return changed;
    }

    public bool Remove(string key) => Drop(key);

    public bool Clear()
    {
        if (_entries.Count == 0) return false;
        _entries.Clear();
        _order.Clear();
        return true;
    }

    /// <summary>
    /// Makes the selection exactly <paramref name="keys"/>: rows already known stay known, the others wait for a load to find them. Whether the set of keys changed.
    /// </summary>
    public bool Replace(IEnumerable<string> keys)
    {
        var given = keys.ToList();
        var wanted = new HashSet<string>(given, StringComparer.Ordinal);
        if (wanted.SetEquals(_entries.Keys)) return false;
        foreach (var key in _entries.Keys.Where(k => !wanted.Contains(k)).ToList()) Drop(key);
        foreach (var key in given)
        {
            if (!_entries.ContainsKey(key)) Put(key, new Entry(default, false));
        }
        return true;
    }

    /// <summary>
    /// Unticks every row that is not in <paramref name="valid"/> (the rows the selection may hold now) and refreshes the rows that are, so a bulk action sees the current data.
    /// Whether a key left.
    /// </summary>
    public bool Retain(IReadOnlyDictionary<string, TItem> valid)
    {
        var removed = false;
        foreach (var key in _entries.Keys.ToList())
        {
            if (valid.TryGetValue(key, out var item)) Put(key, new Entry(item, true));
            else
            {
                Drop(key);
                removed = true;
            }
        }
        return removed;
    }

    /// <summary>Gives the ticked rows their current data where <paramref name="loaded"/> has them, and keeps the others as they are.</summary>
    public void Refresh(IReadOnlyDictionary<string, TItem> loaded)
    {
        foreach (var key in _entries.Keys.ToList())
        {
            if (loaded.TryGetValue(key, out var item)) Put(key, new Entry(item, true));
        }
    }

    /// <summary>The keys as a set that no later change touches.</summary>
    public IReadOnlySet<string> Snapshot() => new HashSet<string>(_entries.Keys, StringComparer.Ordinal);
}
