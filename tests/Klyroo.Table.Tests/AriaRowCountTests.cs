using Bunit;
using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A virtualized table tells assistive technology how many rows it has and where each one sits, the summary rows of its footer included.</summary>
public sealed class AriaRowCountTests : TableHarness
{
    private IRenderedComponent<KlyDataList<Person>> MountVirtualized(DataListSummaries<Person>? summaries) =>
        Mount(
            table: t =>
            {
                t.Add(x => x.Virtualize, true);
                if (summaries is not null) t.Add(x => x.Summaries, summaries);
            },
            columns: cb =>
            {
                var c = 100;
                Column(cb, ref c, "name", "Name");
                Column(cb, ref c, "salary", "Salary", (b, s) => b.AddComponentParameter(s, nameof(KlyDataListFieldColumn<Person>.Summary), DataListSummaryKind.Sum));
            });

    [Fact]
    public void The_summary_rows_of_the_footer_count_in_the_row_count_and_follow_the_last_row_of_data()
    {
        Prepare();
        var cut = MountVirtualized(new DataListSummaries<Person> { Scopes = [DataListSummaryScope.Page, DataListSummaryScope.Filtered] });

        // Four rows of data after the header (1), then the two summary rows.
        Assert.Equal("7", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Equal(["6", "7"], cut.FindAll("tfoot tr").Select(r => r.GetAttribute("aria-rowindex")));
    }

    [Fact]
    public void A_table_that_is_not_virtualized_leaves_the_counting_to_the_browser()
    {
        Prepare();
        var cut = Mount(columns: cb =>
        {
            var c = 100;
            Column(cb, ref c, "salary", "Salary", (b, s) => b.AddComponentParameter(s, nameof(KlyDataListFieldColumn<Person>.Summary), DataListSummaryKind.Sum));
        });

        Assert.Null(cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Null(cut.Find("tfoot tr").GetAttribute("aria-rowindex"));
    }
}
