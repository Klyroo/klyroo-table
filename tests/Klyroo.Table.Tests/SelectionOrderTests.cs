using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The ticked rows come back in the order they were ticked, as <c>SelectedItems</c> promises, after rows were unticked in between too.</summary>
public sealed class SelectionOrderTests
{
    [Fact]
    public void A_row_ticked_after_another_was_unticked_comes_last()
    {
        var selection = new DataListSelection<string>();
        foreach (var row in new[] { "a", "b", "c" }) selection.Set(row, row, true);
        selection.Set("a", "a", false);
        selection.Set("d", "d", true);

        Assert.Equal(["b", "c", "d"], selection.Items());
        Assert.Equal(["b", "c", "d"], selection.Keys);
    }

    [Fact]
    public void Ticking_a_row_again_keeps_its_place_and_unticking_then_ticking_moves_it_to_the_end()
    {
        var selection = new DataListSelection<string>();
        foreach (var row in new[] { "a", "b", "c" }) selection.Set(row, row, true);

        Assert.False(selection.Set("a", "a2", true));
        Assert.Equal(["a2", "b", "c"], selection.Items());

        selection.Remove("b");
        selection.Set("b", "b", true);
        Assert.Equal(["a2", "c", "b"], selection.Items());
    }

    [Fact]
    public void Keys_given_by_the_parent_keep_its_order_and_rows_found_later_keep_theirs()
    {
        var selection = new DataListSelection<string>();
        selection.Set("x", "x", true);
        Assert.True(selection.Replace(["c", "x", "a"]));
        Assert.Equal(["x", "c", "a"], selection.Keys);

        // A load finds the rows: each stays where its key was, and a key the load no longer holds leaves.
        selection.Retain(new Dictionary<string, string> { ["a"] = "A", ["x"] = "X" });
        Assert.Equal(["X", "A"], selection.Items());
    }
}
