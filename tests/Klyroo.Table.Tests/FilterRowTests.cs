using Bunit;
using Klyroo.Query;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The filter row of the table (<see cref="KlyDataListTable{TItem}.FilterRow"/>): a field under each filtered column, bound to the filter rules of the list.</summary>
public sealed class FilterRowTests : TableHarness
{
    private static void Columns(RenderTreeBuilder b)
    {
        var s = 1;
        Column(b, ref s, "name", "Name");
        Column(b, ref s, "team", "Team");
        Column(b, ref s, "salary", "Salary", format: "N0");
        Column(b, ref s, "hired", "Hired");
    }

    private IRenderedComponent<KlyDataList<Person>> MountRow(Action<RenderTreeBuilder>? columns = null, Action<ComponentParameterCollectionBuilder<KlyDataListTable<Person>>>? table = null,
        Action<ComponentParameterCollectionBuilder<KlyDataList<Person>>>? list = null, Action<DataListContext<Person>>? context = null)
    {
        return Mount(columns: columns ?? Columns, list: list, table: t =>
        {
            t.Add(x => x.FilterRow, true);
            table?.Invoke(t);
        }, before: context is null ? null : b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), context);
            b.CloseComponent();
        });
    }

    private static int Rows(IRenderedComponent<KlyDataList<Person>> cut) => cut.FindAll("tbody tr[data-slot=row]").Count;

    [Fact]
    public void A_table_has_no_filter_row_by_default()
    {
        Prepare();
        var cut = Mount();

        Assert.Empty(cut.FindAll("[data-slot=filter-row]"));
        Assert.Single(cut.FindAll("thead tr"));
    }

    [Fact]
    public void The_row_draws_a_named_field_under_each_column_that_has_a_filter()
    {
        Prepare();
        var cut = MountRow();

        var row = cut.Find("thead tr[data-slot=filter-row]");
        var cells = row.QuerySelectorAll("td");
        Assert.Equal(4, cells.Length);
        Assert.Equal("Value for Name", cells[0].QuerySelector("input[data-slot=filter-row-input]")!.GetAttribute("aria-label"));
        Assert.NotNull(cells[1].QuerySelector("[aria-label='Value for Team']"));
        Assert.NotNull(cells[2].QuerySelector("kly-input-number"));
        Assert.Empty(cells[3].Children);
        Assert.Empty(row.QuerySelectorAll("[data-slot=filter-row-clear]"));
    }

    [Fact]
    public async Task Typing_in_a_text_field_filters_by_contains_without_a_history_entry_and_the_button_clears_it()
    {
        Prepare();
        DataListContext<Person>? context = null;
        var cut = MountRow(context: c => context = c);

        await cut.Find("[data-slot=filter-row] input[data-slot=filter-row-input]").TriggerEventAsync("onklychange", new KlyChangeEventArgs { Value = "ali", Sequence = 1 });

        cut.WaitForAssertion(() => Assert.Equal(1, Rows(cut)));
        Assert.Equal(new FilterRule("name", FilterOperator.Contains, new FilterValue.Text("ali")), Assert.Single(context!.State.Filters));
        var clear = cut.Find("[data-slot=filter-row-clear]");
        Assert.Equal("Remove filter Name", clear.GetAttribute("aria-label"));

        await clear.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Equal(4, Rows(cut)));
        Assert.Empty(context.State.Filters);
        Assert.Empty(cut.FindAll("[data-slot=filter-row-clear]"));
    }

    [Fact]
    public async Task A_number_field_filters_by_equality()
    {
        Prepare();
        DataListContext<Person>? context = null;
        var cut = MountRow(context: c => context = c);

        await cut.Find("[data-slot=filter-row] kly-input-number").TriggerEventAsync("onklychange", new KlyChangeEventArgs { Value = "88000", Sequence = 1 });

        cut.WaitForAssertion(() => Assert.Equal(1, Rows(cut)));
        Assert.Equal(new FilterRule("salary", FilterOperator.Is, new FilterValue.Number(88_000m)), Assert.Single(context!.State.Filters));
    }

    [Fact]
    public async Task A_rule_set_elsewhere_with_another_operator_shows_as_the_placeholder_and_can_be_cleared()
    {
        Prepare();
        DataListContext<Person>? context = null;
        var cut = MountRow(context: c => context = c);

        await cut.InvokeAsync(() => context!.SetState(s => s with { Filters = [new FilterRule("name", FilterOperator.Is, new FilterValue.Text("Bob Chen"))] }, QueryHistory.Push));

        cut.WaitForAssertion(() => Assert.Equal(1, Rows(cut)));
        var input = cut.Find("[data-slot=filter-row] input[data-slot=filter-row-input]");
        Assert.Equal("is Bob Chen", input.GetAttribute("placeholder"));
        Assert.True(string.IsNullOrEmpty(input.GetAttribute("value")));
        Assert.Single(cut.FindAll("[data-slot=filter-row-clear]"));
    }

    [Fact]
    public async Task An_option_rule_of_one_value_shows_in_its_select()
    {
        Prepare();
        DataListContext<Person>? context = null;
        var cut = MountRow(context: c => context = c);

        await cut.InvokeAsync(() => context!.SetState(s => s with { Filters = [new FilterRule("team", FilterOperator.IsAnyOf, new FilterValue.List(["Infra"]))] }, QueryHistory.Push));

        cut.WaitForAssertion(() => Assert.Equal(1, Rows(cut)));
        Assert.Contains("Infra", cut.Find("[data-slot=filter-row] td[data-key=team]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_row_works_with_a_provider_that_gets_the_rule_in_its_request()
    {
        Prepare();
        var requests = new List<DataListRequest>();
        var cut = Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, PersonSchema).Add(x => x.UrlSync, false)
            .Add(x => x.Provider, (DataListRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return ValueTask.FromResult(PersonSchema.ExecuteInMemory(People(), request));
            })
            .AddChildContent<KlyDataListTable<Person>>(t => t.Add(x => x.FilterRow, true).AddChildContent(Columns)));
        cut.WaitForAssertion(() => Assert.Equal(4, Rows(cut)));

        await cut.Find("[data-slot=filter-row] input[data-slot=filter-row-input]").TriggerEventAsync("onklychange", new KlyChangeEventArgs { Value = "bob", Sequence = 1 });

        cut.WaitForAssertion(() => Assert.Equal(1, Rows(cut)));
        var rule = Assert.IsType<FilterRule>(Assert.Single(requests[^1].Filter.Children));
        Assert.Equal(("name", FilterOperator.Contains), (rule.Key, rule.Operator));
    }

    [Fact]
    public void A_column_can_opt_out_or_draw_its_own_field()
    {
        Prepare();
        var cut = MountRow(columns: b =>
        {
            var s = 1;
            Column(b, ref s, "name", "Name", (cb, seq) => cb.AddComponentParameter(seq, nameof(KlyDataListFieldColumn<Person>.FilterRow), false));
            Column(b, ref s, "team", "Team", (cb, seq) => cb.AddComponentParameter(seq, nameof(KlyDataListFieldColumn<Person>.FilterTemplate),
                (RenderFragment<DataListFilterCellContext<Person>>)(ctx => tb =>
                {
                    tb.OpenElement(0, "button");
                    tb.AddAttribute(1, "data-test", "backend");
                    tb.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => ctx.Apply(new FilterRule(ctx.Key, FilterOperator.Is, new FilterValue.Text("Backend")))));
                    tb.AddContent(3, ctx.Label);
                    tb.CloseElement();
                })));
        });

        var cells = cut.Find("[data-slot=filter-row]").QuerySelectorAll("td");
        Assert.Empty(cells[0].Children);
        cut.Find("[data-test=backend]").Click();
        cut.WaitForAssertion(() => Assert.Equal(2, Rows(cut)));
        Assert.Equal("Team", cut.Find("[data-test=backend]").TextContent);
    }

    [Fact]
    public void A_static_render_has_no_filter_row()
    {
        Prepare(interactive: false);
        var cut = MountRow();

        Assert.Empty(cut.FindAll("[data-slot=filter-row]"));
    }

    [Fact]
    public void A_virtualized_table_counts_the_filter_row()
    {
        Prepare();
        var cut = MountRow(table: t => t.Add(x => x.Virtualize, true));

        Assert.Equal("6", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Equal("2", cut.Find("[data-slot=filter-row]").GetAttribute("aria-rowindex"));
        Assert.Equal("3", cut.FindAll("tbody tr[data-slot=row]")[0].GetAttribute("aria-rowindex"));
    }
}
