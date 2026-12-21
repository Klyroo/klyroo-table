using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A tree is built from the data as given: a row that lists one of its ancestors as a child is left out there instead of recursing for ever.</summary>
public sealed class TreeCycleTests
{
    public sealed class Node(string name)
    {
        public string Name { get; } = name;

        public List<Node> Children { get; } = [];
    }

    [Fact]
    public void A_tree_whose_rows_list_an_ancestor_among_their_children_ends()
    {
        var root = new Node("root");
        var child = new Node("child");
        var grandchild = new Node("grandchild");
        root.Children.Add(child);
        child.Children.Add(grandchild);
        // A cycle in the data, and a row that lists itself.
        grandchild.Children.Add(root);
        child.Children.Add(child);

        var tree = new DataListTree<Node> { Children = n => n.Children, DefaultExpanded = true };
        var (roots, all) = tree.BuildTree([root]);

        Assert.Single(roots);
        Assert.Equal(new[] { "root", "child", "grandchild" }, all.Select(n => n.Item.Name));
        Assert.False(all[2].HasChildren);
        // The repeat is left out before the last sibling is decided.
        Assert.True(all[1].IsLast);
        Assert.True(all[2].IsLast);
    }

    [Fact]
    public void A_row_listed_under_two_parents_shows_under_both_when_the_schema_has_no_row_key()
    {
        var shared = new Node("shared");
        var a = new Node("a");
        var b = new Node("b");
        a.Children.Add(shared);
        b.Children.Add(shared);

        var (_, all) = new DataListTree<Node> { Children = n => n.Children }.BuildTree([a, b]);

        Assert.Equal(new[] { "a", "shared", "b", "shared" }, all.Select(n => n.Item.Name));
    }
}
