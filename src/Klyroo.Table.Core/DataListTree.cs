using Klyroo.Query;

namespace Klyroo.Table;

/// <summary>Which rows of a hierarchical tree table can be selected with checkboxes.</summary>
public enum DataListTreeSelectionMode
{
    /// <summary>Every row in the tree (roots and descendants) has its own independent selection checkbox.</summary>
    All,

    /// <summary>Only top-level root rows (depth 0) have a selection checkbox; descendant rows reserve the selection column width.</summary>
    Roots,
}

/// <summary>
/// One node in the flattened hierarchy produced by <c>DataListTree{TItem}</c> over the loaded top-level rows of a data list.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListTreeNode<TItem>
{
    internal DataListTreeNode(
        string key,
        TItem item,
        int depth,
        DataListTreeNode<TItem>? parent,
        int rootIndex,
        bool isLast,
        IReadOnlyList<bool> ancestorContinuations)
    {
        Key = key;
        Item = item;
        Depth = depth;
        Parent = parent;
        RootIndex = rootIndex;
        IsLast = isLast;
        AncestorContinuations = ancestorContinuations;
    }

    /// <summary>Unique key of the row across the tree.</summary>
    public string Key { get; }

    /// <summary>The row data item.</summary>
    public TItem Item { get; }

    /// <summary>Nesting depth: <c>0</c> for top-level root rows, <c>1</c> for immediate children, etc.</summary>
    public int Depth { get; }

    /// <summary>Parent tree node, or <see langword="null"/> for top-level root rows.</summary>
    public DataListTreeNode<TItem>? Parent { get; }

    /// <summary>Zero-based index of the top-level root ancestor.</summary>
    public int RootIndex { get; }

    /// <summary>Child tree nodes.</summary>
    public IReadOnlyList<DataListTreeNode<TItem>> Children { get; internal set; } = [];

    /// <summary>
    /// Whether the children of this node are known. <see langword="false"/> for a node whose children <c>DataListTree{TItem}.LoadChildrenAsync</c> has still to load: <see cref="Children"/> is empty until then.
    /// </summary>
    public bool ChildrenLoaded { get; internal set; } = true;

    /// <summary>Whether this node can be expanded: it has at least one child node, or its children are not loaded yet (<see cref="ChildrenLoaded"/>).</summary>
    public bool HasChildren => Children.Count > 0 || !ChildrenLoaded;

    /// <summary>Whether this node is the last sibling of its parent.</summary>
    public bool IsLast { get; }

    /// <summary>
    /// For each ancestor depth from <c>1</c> to <c>Depth - 1</c>, whether that ancestor has further siblings below it
    /// (used to draw vertical continuation rails).
    /// </summary>
    public IReadOnlyList<bool> AncestorContinuations { get; }
}

/// <summary>What <see cref="DataListTree{TItem}.LoadChildrenAsync"/> is asked for: the children of one row of a tree.</summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListTreeLoadContext<TItem>
{
    /// <summary>Creates a context; a test of a loader makes its own.</summary>
    /// <param name="item">The row whose children are wanted.</param>
    /// <param name="depth">The depth of that row, <c>0</c> for a row of the page.</param>
    /// <param name="request">The request of the rows on screen.</param>
    public DataListTreeLoadContext(TItem item, int depth = 0, DataListRequest? request = null)
    {
        Item = item;
        Depth = depth;
        Request = request;
    }

    /// <summary>The row whose children are wanted.</summary>
    public TItem Item { get; }

    /// <summary>The depth of <see cref="Item"/> in the tree: <c>0</c> for a row of the page, so its children are at <c>1</c>.</summary>
    public int Depth { get; }

    /// <summary>The request the rows on screen were loaded with, to give the children the same sort, or to leave out those its filters do not keep. The list itself neither sorts nor filters what the loader returns.</summary>
    public DataListRequest? Request { get; }
}

/// <summary>
/// Hierarchical tree configuration for <c>KlyDataListTable{TItem}</c>.
/// Child rows travel with their parent item (<c>Children</c>) or load when their parent is expanded (<c>LoadChildrenAsync</c>), expand and collapse with a chevron button (mouse, Enter/Space, or ArrowRight/ArrowLeft)
/// and visual rail connectors, and participate in row selection according to <c>SelectionMode</c>.
/// When a tree is configured on <c>KlyDataListTable{TItem}</c>, summary rows and visual groups are disabled on the table.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListTree<TItem>
{
    /// <summary>Creates a tree configuration. <see cref="Children"/>, <see cref="LoadChildrenAsync"/> or both are needed.</summary>
    public DataListTree() { }

    /// <summary>
    /// Extracts the child items of a row. Null items, nodes whose key duplicates an earlier node in the tree and rows that are one of their own ancestors (a cycle in the data) are skipped.
    /// With <see cref="LoadChildrenAsync"/> it is optional: give it when some rows arrive with their children, and return <see langword="null"/> for a row whose children are still to load.
    /// </summary>
    public Func<TItem, IEnumerable<TItem>?>? Children { get; init; }

    /// <summary>
    /// Loads the children of a row (<see cref="DataListTreeLoadContext{TItem}.Item"/>) the first time the user expands it. The table shows a loading line under the row, keeps the children for the next time, and on a failure shows a message with a button to try again.
    /// The token is cancelled when the list goes away or gets other rows. Needs a <c>RowKey</c> in the schema of the list: the loaded children are kept by it. Only an interactive page loads children.
    /// </summary>
    public Func<DataListTreeLoadContext<TItem>, CancellationToken, ValueTask<IReadOnlyList<TItem>>>? LoadChildrenAsync { get; init; }

    /// <summary>
    /// With <see cref="LoadChildrenAsync"/>, whether a row whose children are not loaded has any, so that a leaf shows no chevron (<c>e =&gt; e.ReportCount &gt; 0</c>). Without it every such row can be expanded, and one
    /// that turns out to have no children says so. Ignored without <see cref="LoadChildrenAsync"/>.
    /// </summary>
    public Func<TItem, bool>? HasChildren { get; init; }

    /// <summary>
    /// Whether all branch nodes start expanded by default (<see langword="false"/> by default).
    /// When <c>DefaultExpandedDepth</c> is set, it takes precedence over this flag. It never loads anything: a node whose children are not loaded (<see cref="LoadChildrenAsync"/>) starts collapsed.
    /// </summary>
    public bool DefaultExpanded { get; init; }

    /// <summary>
    /// Optional number of nesting levels expanded by default (<c>0</c> = none, <c>1</c> = root branches expanded, <c>2</c> = roots and their children expanded, etc.).
    /// Overrides <c>DefaultExpanded</c> when not <see langword="null"/>. Like it, it only expands nodes whose children are loaded.
    /// </summary>
    public int? DefaultExpandedDepth { get; init; }

    /// <summary>
    /// Which rows in the tree display a selection checkbox (<c>DataListTreeSelectionMode.All</c> by default).
    /// </summary>
    public DataListTreeSelectionMode SelectionMode { get; init; } = DataListTreeSelectionMode.All;

    /// <summary>Whether a branch node at <paramref name="depth"/> starts expanded according to the baseline settings.</summary>
    public bool IsDefaultExpanded(int depth) =>
        DefaultExpandedDepth is { } maxDepth ? depth < maxDepth : DefaultExpanded;

    /// <summary>
    /// Builds the tree of nodes for the given top-level rows, reading each row's children with <see cref="Children"/>. Each node is keyed by the row key of
    /// <paramref name="schema"/> when it has one (and the key is not empty), else by its position in the walk; a row whose key was already seen is skipped, with its children, and so is
    /// a row listed among the children of one of its descendants (the same instance), so data with a cycle ends. It loads nothing: a row whose children are still to load by
    /// <see cref="LoadChildrenAsync"/> gives a node with <see cref="DataListTreeNode{TItem}.ChildrenLoaded"/> <see langword="false"/>.
    /// </summary>
    /// <param name="rootItems">The top-level rows.</param>
    /// <param name="schema">The schema that gives each row its key. Optional; without a row key every row gets a key from its position.</param>
    /// <returns>The top-level nodes, and every node in depth-first order.</returns>
    /// <exception cref="InvalidOperationException">The tree has neither <see cref="Children"/> nor <see cref="LoadChildrenAsync"/>.</exception>
    public (IReadOnlyList<DataListTreeNode<TItem>> Roots, IReadOnlyList<DataListTreeNode<TItem>> AllNodes) BuildTree(
        IReadOnlyList<TItem> rootItems,
        DataListSchema<TItem>? schema = null) => BuildTree(rootItems, schema, null);

    /// <summary>The tree with the children a list has loaded so far: <paramref name="loadedChildren"/> gives those of the row with a key, or <see langword="null"/> when they were not loaded.</summary>
    internal (IReadOnlyList<DataListTreeNode<TItem>> Roots, IReadOnlyList<DataListTreeNode<TItem>> AllNodes) BuildTree(
        IReadOnlyList<TItem> rootItems,
        DataListSchema<TItem>? schema,
        Func<string, IReadOnlyList<TItem>?>? loadedChildren)
    {
        if (Children is null && LoadChildrenAsync is null)
        {
            throw new InvalidOperationException($"{nameof(DataListTree<TItem>)} has no children: give it {nameof(Children)} (the rows a row carries), {nameof(LoadChildrenAsync)} (what loads them when the row is expanded), or both.");
        }
        if (rootItems.Count == 0) return ([], []);

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        var allNodes = new List<DataListTreeNode<TItem>>(rootItems.Count * 2);
        var autoIndex = 0;
        // The rows on the path from the root to the level being built. A row that lists one of them among its children (a cycle in the data) is skipped: without a row key
        // nothing else tells the repeat, and the walk would never end. A row listed under two parents is not a cycle and shows under both.
        var ancestors = typeof(TItem).IsValueType ? null : new HashSet<object>(ReferenceEqualityComparer.Instance);

        string ResolveKey(TItem item)
        {
            autoIndex++;
            if (schema is { HasRowKey: true })
            {
                var k = schema.GetRowKey(item);
                if (!string.IsNullOrEmpty(k)) return k;
            }
            return "#" + autoIndex;
        }

        List<DataListTreeNode<TItem>> BuildLevel(
            IReadOnlyList<TItem> items,
            int depth,
            DataListTreeNode<TItem>? parent,
            int rootIndex,
            IReadOnlyList<bool> continuations)
        {
            // Filter out nulls and duplicate keys first so IsLast is accurate for the remaining siblings.
            var valid = new List<(string Key, TItem Item)>(items.Count);
            foreach (var item in items)
            {
                if (item is null || (ancestors is not null && ancestors.Contains(item))) continue;
                var key = ResolveKey(item);
                if (!seenKeys.Add(key)) continue;
                valid.Add((key, item));
            }

            var nodes = new List<DataListTreeNode<TItem>>(valid.Count);
            for (var i = 0; i < valid.Count; i++)
            {
                var (key, item) = valid[i];
                var isLast = i == valid.Count - 1;
                var currentRootIndex = depth == 0 ? i : rootIndex;
                var node = new DataListTreeNode<TItem>(key, item, depth, parent, currentRootIndex, isLast, continuations);
                allNodes.Add(node);

                var rawChildren = (loadedChildren?.Invoke(key) ?? Children?.Invoke(item))?.Where(c => c is not null).ToList();
                // Not loaded: nothing was loaded for it, and it did not come with children. An empty list counts as "none" unless HasChildren says there are some.
                if (LoadChildrenAsync is not null && rawChildren is not { Count: > 0 } && loadedChildren?.Invoke(key) is null)
                {
                    node.ChildrenLoaded = HasChildren is { } hasChildren ? !hasChildren(item) : rawChildren is not null;
                }
                if (rawChildren is { Count: > 0 })
                {
                    IReadOnlyList<bool> childContinuations = depth == 0
                        ? []
                        : [.. continuations, !isLast];
                    ancestors?.Add(item!);
                    node.Children = BuildLevel(rawChildren, depth + 1, node, currentRootIndex, childContinuations);
                    ancestors?.Remove(item!);
                }

                nodes.Add(node);
            }
            return nodes;
        }

        var roots = BuildLevel(rootItems, 0, null, 0, []);
        return (roots, allNodes);
    }

    internal static IReadOnlyList<DataListTreeNode<TItem>> FlattenVisible(
        IReadOnlyList<DataListTreeNode<TItem>> roots,
        Func<DataListTreeNode<TItem>, bool> isExpanded)
    {
        if (roots.Count == 0) return [];
        var result = new List<DataListTreeNode<TItem>>(roots.Count * 2);

        void Walk(IReadOnlyList<DataListTreeNode<TItem>> level)
        {
            foreach (var node in level)
            {
                result.Add(node);
                if (node.HasChildren && isExpanded(node))
                {
                    Walk(node.Children);
                }
            }
        }

        Walk(roots);
        return result;
    }
}
