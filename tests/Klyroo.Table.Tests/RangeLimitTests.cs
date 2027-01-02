using Bunit;
using Klyroo.Query;
using Klyroo.UI;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The hint of a date filter that limits its range (<see cref="DataListFilter.WithMaxRangeDays"/>).</summary>
public sealed class RangeLimitTests : TableHarness
{
    [Theory]
    [InlineData(1, "At most 1 day")]
    [InlineData(7, "At most 7 days")]
    public void The_hint_counts_its_days(int days, string hint)
    {
        Prepare();
        var schema = DataListSchema.For<Person>(s => s
            .RowKey(p => p.Id)
            .Field(p => p.Hired, f => f.Key("hired").Filter(DataListFilter.Date().WithMaxRangeDays(days))));
        var day = new FilterValue.Date(new DateOnly(2026, 1, 3));
        var cut = Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, schema)
            .Add(x => x.Items, People())
            .Add(x => x.UrlSync, false)
            .Add(x => x.State, new DataListState("", [new FilterRule("hired", FilterOperator.Between, new FilterValue.DateRange(day.Value, day.Value))], [], 1, 25, DataListLayout.Table))
            .AddChildContent(b =>
            {
                b.OpenComponent<KlyDataListFilterEditor<Person>>(0);
                b.AddComponentParameter(1, nameof(KlyDataListFilterEditor<Person>.Key), "hired");
                b.CloseComponent();
            }));

        Assert.Equal(hint, cut.Find("[data-slot=filter-range-limit]").TextContent);
    }

    [Fact]
    public void Every_language_has_a_hint_for_one_day()
    {
        foreach (var (code, messages) in KlyTableLocales.Tables)
        {
            Assert.Contains("{0}", messages.FilterMaxRangeOneDay);
            // The languages that decline the noun change it; the others write the number apart or have no plural.
            if (code is not ("ja" or "zh-Hans" or "ar" or "ru")) Assert.NotEqual(messages.FilterMaxRangeDays, messages.FilterMaxRangeOneDay);
        }
    }
}
