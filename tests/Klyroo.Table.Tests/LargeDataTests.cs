using System.Linq.Expressions;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>
/// What a render of the table costs with many rows: work that depends only on the result (the footer summaries, the tree, the row keys) is done once per result,
/// not once per render, because a list renders again for every ticked box, loading flag and expanded row.
/// </summary>
public sealed class LargeDataTests : TableHarness
{
    private DataListContext<Person>? _context;

    private void Capture(RenderTreeBuilder b)
    {
        b.OpenComponent<CaptureContext>(0);
        b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
        b.CloseComponent();
    }

    private static Person[] ManyPeople(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new Person(i, $"Person {i:D5}", i % 3 == 0 ? "Backend" : "Frontend", 1000m + i, new DateOnly(2024, 1, 1).AddDays(i % 300)))];

    [Fact]
    public async Task Ticking_a_row_does_not_compute_the_footer_summary_or_run_the_filtered_query_again()
    {
        Prepare();
        var summaries = 0;
        var cut = Mount(
            list: l => l.Add(x => x.Selectable, true),
            before: Capture,
            items: ManyPeople(500),
            columns: cb =>
            {
                var c = 100;
                Column(cb, ref c, "name", "Name");
                cb.OpenComponent<KlyDataListColumn<Person, decimal>>(c);
                cb.AddComponentParameter(c + 1, nameof(KlyDataListColumn<Person, decimal>.Property), (Expression<Func<Person, decimal>>)(p => p.Salary));
                cb.AddComponentParameter(c + 2, nameof(KlyDataListColumn<Person, decimal>.SummaryValue), (Func<IReadOnlyList<Person>, decimal>)(rows =>
                {
                    summaries++;
                    return rows.Sum(r => r.Salary);
                }));
                cb.CloseComponent();
            });

        // The footer adds up every row the list matches (500), not only the page.
        Assert.Contains("625250", new string([.. cut.Find("tfoot").TextContent.Where(char.IsDigit)]));
        var computed = summaries;
        Assert.True(computed > 0);
        var filtered = _context!.FilteredRows();
        Assert.Equal(500, filtered.Count);

        cut.Find("tbody tr:first-child input[data-select=row]").Change(true);
        cut.Find("tbody tr:nth-child(2) input[data-select=row]").Change(true);

        Assert.Equal(2, _context.SelectedKeys.Count);
        Assert.Equal(computed, summaries);
        Assert.Same(filtered, _context.FilteredRows());

        // A new result (another search) is summed again.
        await cut.InvokeAsync(() => _context.SetState(s => s with { Search = "Person 0000" }));
        cut.WaitForAssertion(() => Assert.True(summaries > computed));
        Assert.Equal(9, _context.FilteredRows().Count);
    }

    [Fact]
    public void Ticking_or_expanding_a_row_of_a_tree_does_not_walk_the_children_of_every_row_again()
    {
        Prepare();
        var walks = 0;
        var people = ManyPeople(60);
        // Every row of the first ten has five reports among the others.
        var reports = people.Take(10).ToDictionary(p => p.Id, p => people.Skip(10 + (p.Id - 1) * 5).Take(5).ToList());
        var tree = new DataListTree<Person>
        {
            Children = p =>
            {
                walks++;
                return reports.TryGetValue(p.Id, out var children) ? children : null;
            },
        };
        var cut = Mount(
            table: t => t.Add(x => x.Tree, tree),
            list: l => l.Add(x => x.Selectable, true),
            before: Capture,
            items: people.Take(10).ToArray());

        Assert.Equal(10, cut.FindAll("tbody tr[data-slot=row]").Count);
        var walked = walks;
        Assert.True(walked > 0);

        cut.Find("tbody tr:first-child input[data-select=row]").Change(true);
        Assert.Equal(walked, walks);

        cut.Find("tbody tr:first-child button[data-slot=tree-toggle]").Click();
        Assert.Equal(15, cut.FindAll("tbody tr[data-slot=row]").Count);
        Assert.Equal(walked, walks);
        Assert.False(_context!.AllExpanded);
        Assert.Equal(10, _context.TreeBranchCount);
        Assert.Equal(walked, walks);
    }

    [Fact]
    public void Ticking_a_row_does_not_rebuild_the_keys_of_every_row_of_the_table()
    {
        Prepare();
        var cut = Mount(list: l => l.Add(x => x.Selectable, true).Add(x => x.PagingMode, DataListPagingMode.None), items: ManyPeople(300));
        var table = cut.FindComponent<KlyDataListTable<Person>>().Instance;
        Assert.Equal(300, cut.FindAll("tbody tr[data-slot=row]").Count);
        var built = table.RowEntryBuilds;

        cut.Find("tbody tr:first-child input[data-select=row]").Change(true);
        cut.Find("tbody tr:nth-child(3) input[data-select=row]").Change(true);

        Assert.Equal(built, table.RowEntryBuilds);
        Assert.Equal(2, cut.FindAll("tbody input[data-select=row]:checked").Count);
    }
}
