using Bunit;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>
/// A ticked box renders what shows the selection (the box, the select-all box, the selection bar), not the whole list: the table, the pagination and the result count stay as they are.
/// Code that listens to <see cref="DataListContext{TItem}.Changed"/> is still told.
/// </summary>
public sealed class SelectionRenderTests : TableHarness
{
    private DataListContext<Person>? _context;

    private void Parts(RenderTreeBuilder b)
    {
        b.OpenComponent<CaptureContext>(0);
        b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
        b.CloseComponent();
        b.OpenComponent<KlyDataListPagination<Person>>(2);
        b.CloseComponent();
        b.OpenComponent<KlyDataListResultCount<Person>>(3);
        b.CloseComponent();
        b.OpenComponent<KlyDataListSelectionActions<Person>>(4);
        b.CloseComponent();
    }

    private static Person[] Many() =>
        [.. Enumerable.Range(1, 30).Select(i => new Person(i, $"Person {i:D2}", i % 2 == 0 ? "Backend" : "Frontend", 1000m + i, new DateOnly(2024, 1, 1)))];

    [Fact]
    public void Ticking_a_row_renders_the_selection_parts_only()
    {
        Prepare();
        // The table asks for the classes of every row each time it renders; bUnit's RenderCount of the table would also count the renders of the boxes inside it.
        var tableRenders = 0;
        var cut = Mount(
            list: l => l.Add(x => x.Selectable, true),
            table: t => t.Add(x => x.RowClass, (Func<Person, string?>)(_ =>
            {
                tableRenders++;
                return null;
            })),
            before: Parts,
            items: Many());
        var pagination = cut.FindComponent<KlyDataListPagination<Person>>();
        var count = cut.FindComponent<KlyDataListResultCount<Person>>();
        var bar = cut.FindComponent<KlyDataListSelectionActions<Person>>();
        var selectAll = cut.FindComponent<DataListSelectAll<Person>>();
        var (tableBefore, paginationRenders, countRenders, barRenders, selectAllRenders) = (tableRenders, pagination.RenderCount, count.RenderCount, bar.RenderCount, selectAll.RenderCount);
        Assert.True(tableBefore > 0);
        var changed = 0;
        _context!.Changed += () => changed++;

        cut.Find("tbody tr:first-child input[data-select=row]").Change(true);
        cut.Find("tbody tr:nth-child(2) input[data-select=row]").Change(true);

        Assert.Equal(2, _context.SelectedCount);
        cut.WaitForAssertion(() => Assert.Contains("2", cut.Find("[data-slot=selection-status]").TextContent));
        Assert.True(bar.RenderCount > barRenders);
        Assert.True(selectAll.RenderCount > selectAllRenders);
        Assert.Equal(2, changed);
        Assert.Equal(tableBefore, tableRenders);
        Assert.Equal(paginationRenders, pagination.RenderCount);
        Assert.Equal(countRenders, count.RenderCount);
    }

    [Fact]
    public async Task A_change_that_is_not_the_selection_still_renders_every_part()
    {
        Prepare();
        var cut = Mount(list: l => l.Add(x => x.Selectable, true), before: Parts, items: Many());
        var table = cut.FindComponent<KlyDataListTable<Person>>();
        var pagination = cut.FindComponent<KlyDataListPagination<Person>>();
        var (tableRenders, paginationRenders) = (table.RenderCount, pagination.RenderCount);

        await cut.InvokeAsync(() => _context!.SetState(s => s with { Page = 2 }));

        cut.WaitForAssertion(() => Assert.Contains("Person 11", cut.Find("tbody").TextContent));
        Assert.True(table.RenderCount > tableRenders);
        Assert.True(pagination.RenderCount > paginationRenders);
    }

    [Fact]
    public void The_footer_of_the_selection_follows_the_ticked_rows_without_a_render_of_the_table()
    {
        Prepare();
        var cut = Mount(
            list: l => l.Add(x => x.Selectable, true),
            items: Many(),
            table: t => t.Add(x => x.Summaries, new DataListSummaries<Person> { Scope = DataListSummaryScope.Selection }),
            columns: cb =>
            {
                var c = 100;
                Column(cb, ref c, "name", "Name");
                Column(cb, ref c, "salary", "Salary", (b, s) => b.AddComponentParameter(s, nameof(KlyDataListFieldColumn<Person>.Summary), DataListSummaryKind.Sum), format: "F0");
            });

        cut.Find("tbody tr:first-child input[data-select=row]").Change(true);
        cut.Find("tbody tr:nth-child(2) input[data-select=row]").Change(true);

        // Person 01 and Person 02: 1001 + 1002.
        cut.WaitForAssertion(() => Assert.Contains("2003", cut.Find("tfoot").TextContent));
    }
}
