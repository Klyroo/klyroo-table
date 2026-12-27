using Bunit;
using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>
/// The grid keyboard mode of the table (<see cref="DataListKeyboardNavigation.Grid"/>): the markup and the call that starts the browser side. The keys themselves are handled in the
/// browser and tested in tests/js/grid-navigation.test.mjs.
/// </summary>
public sealed class GridKeyboardTests : TableHarness
{
    private const string Start = "Klyroo.tools.gridNavigation";

    [Fact]
    public void The_grid_mode_makes_the_table_an_aria_grid_and_starts_the_keys_in_the_browser()
    {
        Prepare();
        var cut = Mount(table: t => t.Add(x => x.KeyboardNavigation, DataListKeyboardNavigation.Grid));

        var table = cut.Find("table");
        Assert.Equal("grid", table.GetAttribute("role"));
        Assert.Equal("true", table.GetAttribute("data-kly-grid"));
        var call = Assert.Single(JSInterop.Invocations[Start]);
        Assert.Single(call.Arguments);
    }

    [Fact]
    public async Task The_browser_side_is_started_once_whatever_the_renders()
    {
        Prepare();
        var cut = Mount(table: t => t.Add(x => x.KeyboardNavigation, DataListKeyboardNavigation.Grid));
        await cut.InvokeAsync(() => cut.Instance.SetState(s => s with { Search = "Alice" }, QueryHistory.Push));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody tr[data-slot=row]")));

        Assert.Single(JSInterop.Invocations[Start]);
    }

    [Fact]
    public void A_table_is_a_plain_table_by_default()
    {
        Prepare();
        var cut = Mount();

        Assert.Null(cut.Find("table").GetAttribute("role"));
        Assert.Null(cut.Find("table").GetAttribute("data-kly-grid"));
        Assert.Empty(JSInterop.Invocations[Start]);
    }

    [Fact]
    public void A_static_render_has_no_grid_and_starts_nothing()
    {
        Prepare(interactive: false);
        var cut = Mount(table: t => t.Add(x => x.KeyboardNavigation, DataListKeyboardNavigation.Grid));

        Assert.Null(cut.Find("table").GetAttribute("role"));
        Assert.Empty(JSInterop.Invocations[Start]);
    }

    [Fact]
    public void The_grid_mode_keeps_the_row_count_of_a_virtualized_table()
    {
        Prepare();
        var cut = Mount(table: t => t.Add(x => x.KeyboardNavigation, DataListKeyboardNavigation.Grid).Add(x => x.Virtualize, true));

        Assert.Equal("grid", cut.Find("table").GetAttribute("role"));
        Assert.Equal("5", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Equal("1", cut.Find("thead tr").GetAttribute("aria-rowindex"));
    }
}
