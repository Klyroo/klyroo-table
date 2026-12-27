using System.Collections;

namespace Klyroo.Table;

/// <summary>
/// The rows of a cursor-paged list that pages were appended to. The results of the pages appended one after the other share one store, and each
/// sees the rows up to its own count: a page adds its rows to the store instead of copying every row already loaded into a new list (O(page) per
/// page instead of O(rows), which made a long scroll allocate in O(rows²)), and an earlier result still reads exactly the rows it had.
/// </summary>
internal sealed class CursorRows<TItem> : IReadOnlyList<TItem>
{
    private readonly List<TItem> _store;

    private CursorRows(List<TItem> store)
    {
        _store = store;
        Count = store.Count;
    }

    public int Count { get; }

    public TItem this[int index] => (uint)index < (uint)Count ? _store[index] : throw new ArgumentOutOfRangeException(nameof(index));

    public IEnumerator<TItem> GetEnumerator()
    {
        for (var i = 0; i < Count; i++) yield return _store[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// The rows of <paramref name="previous"/> followed by those <paramref name="append"/> adds. They go to the store of <paramref name="previous"/> when
    /// it is the last result of that store (nothing was added after it); otherwise, or for another list, to a new store that starts with a copy.
    /// </summary>
    /// <param name="previous">The rows on screen.</param>
    /// <param name="extra">How many rows the page may add, to size a new store.</param>
    /// <param name="append">Adds the rows of the page to the store.</param>
    public static CursorRows<TItem> Append(IReadOnlyList<TItem> previous, int extra, Action<List<TItem>> append)
    {
        List<TItem> store;
        if (previous is CursorRows<TItem> rows && rows.Count == rows._store.Count)
        {
            store = rows._store;
        }
        else
        {
            store = new List<TItem>(previous.Count + extra);
            store.AddRange(previous);
        }
        append(store);
        return new CursorRows<TItem>(store);
    }
}
