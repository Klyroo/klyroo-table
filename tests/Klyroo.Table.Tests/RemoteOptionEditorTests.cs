using Bunit;
using Klyroo.Query;
using Klyroo.UI;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>
/// The editor of an option filter whose options come from a remote source (<see cref="DataListFilter.WithRemoteOptions"/>): it loads a page when it is shown, searches the source,
/// shows the error with a retry, keeps the selected values that no page holds, and labels a ticked value.
/// </summary>
public sealed class RemoteOptionEditorTests : TableHarness
{
    private static readonly DataListFilterOption[] Teams =
    [
        new("Backend", "Backend team"),
        new("Frontend", "Frontend team"),
        new("Infra", "Infra team"),
        new("Quality", "Quality team"),
    ];

    private sealed class Source
    {
        public List<DataListOptionsRequest> Requests { get; } = [];

        public bool Fail { get; set; }

        public ValueTask<DataListOptionsPage> Provide(DataListOptionsRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (Fail) throw new InvalidOperationException("The source is down.");
            var matching = Teams.Where(t => t.Label.Contains(request.Search, StringComparison.OrdinalIgnoreCase)).ToList();
            var page = matching.Skip(request.Skip).Take(request.Take).ToList();
            return ValueTask.FromResult(new DataListOptionsPage(page, request.Skip + page.Count < matching.Count));
        }
    }

    private DataListContext<Person>? _context;

    private IRenderedComponent<KlyDataList<Person>> Mount(Source source, int pageSize = 25, int minLength = 0, DataListOptionsResolver? resolver = null, DataListState? state = null)
    {
        Prepare();
        var schema = DataListSchema.For<Person>(s => s
            .RowKey(p => p.Id)
            .Field(p => p.Name, f => f.Key("name").Sortable())
            .Field(p => p.Team, f => f.Key("team").Filter(DataListFilter.Option().WithRemoteOptions(source.Provide, resolver, pageSize, minLength))));
        return Render<KlyDataList<Person>>(p =>
        {
            p.Add(x => x.Schema, schema).Add(x => x.Items, People()).Add(x => x.UrlSync, false);
            if (state is not null) p.Add(x => x.State, state);
            p.AddChildContent(b =>
            {
                b.OpenComponent<CaptureContext>(0);
                b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
                b.CloseComponent();
                b.OpenComponent<KlyDataListFilterEditor<Person>>(2);
                b.AddComponentParameter(3, nameof(KlyDataListFilterEditor<Person>.Key), "team");
                b.CloseComponent();
            });
        });
    }

    private static IReadOnlyList<string> Listed(IRenderedComponent<KlyDataList<Person>> cut) =>
        [.. cut.FindAll("[data-slot=filter-remote] li[data-value]").Select(li => li.GetAttribute("data-value")!)];

    [Fact]
    public void The_first_page_is_loaded_once_and_listed_in_the_order_of_the_source()
    {
        var source = new Source();
        var cut = Mount(source, pageSize: 2);

        cut.WaitForAssertion(() => Assert.Equal(["Backend", "Frontend"], Listed(cut)));
        var request = Assert.Single(source.Requests);
        Assert.Equal(new DataListOptionsRequest("", 0, 2, null), request);
        Assert.Contains("Backend team", cut.Find("[data-slot=filter-remote] li[data-value=Backend]").TextContent);
    }

    [Fact]
    public async Task A_search_asks_the_source_and_lists_only_what_it_answers()
    {
        var source = new Source();
        var cut = Mount(source);
        cut.WaitForAssertion(() => Assert.Equal(4, Listed(cut).Count));

        await cut.Find("[data-slot=filter-editor] input[type=search]").TriggerEventAsync("onklychange", new KlyChangeEventArgs { Value = "end", Sequence = 1 });

        cut.WaitForAssertion(() => Assert.Equal(["Backend", "Frontend"], Listed(cut)));
        Assert.Equal("end", source.Requests[^1].Search);
    }

    [Fact]
    public async Task A_search_shorter_than_the_minimum_is_not_sent_and_says_how_long_it_must_be()
    {
        var source = new Source();
        var cut = Mount(source, minLength: 3);
        cut.WaitForAssertion(() => Assert.Equal(4, Listed(cut).Count));
        var asked = source.Requests.Count;

        await cut.Find("[data-slot=filter-editor] input[type=search]").TriggerEventAsync("onklychange", new KlyChangeEventArgs { Value = "fr", Sequence = 1 });

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-slot=filter-options-hint]")));
        Assert.Empty(Listed(cut));
        Assert.Equal(asked, source.Requests.Count);
    }

    [Fact]
    public void A_failing_source_shows_an_error_and_the_retry_loads_the_page()
    {
        var source = new Source { Fail = true };
        var cut = Mount(source);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-slot=filter-options-error]")));
        Assert.Empty(Listed(cut));

        source.Fail = false;
        cut.Find("[data-slot=filter-options-retry]").Click();

        cut.WaitForAssertion(() => Assert.Equal(4, Listed(cut).Count));
        Assert.Empty(cut.FindAll("[data-slot=filter-options-error]"));
    }

    [Fact]
    public void Ticking_an_option_filters_the_list_and_remembers_its_label()
    {
        var source = new Source();
        var cut = Mount(source);
        cut.WaitForAssertion(() => Assert.Equal(4, Listed(cut).Count));

        cut.Find("[data-slot=filter-remote] li[data-value=Infra] input[type=checkbox]").Change(true);

        cut.WaitForAssertion(() => Assert.Equal("team", Assert.Single(_context!.State.Filters).Key));
        Assert.Equal("Infra team", _context!.OptionLabelOf("team", "Infra"));
        cut.WaitForAssertion(() => Assert.Single(_context!.Rows));
    }

    [Fact]
    public void A_selected_value_that_no_page_holds_is_listed_first_with_the_label_the_resolver_gives()
    {
        var source = new Source();
        DataListOptionsResolver resolver = (values, _) =>
            ValueTask.FromResult<IReadOnlyList<DataListFilterOption>>([.. values.Where(v => v == "ops").Select(v => new DataListFilterOption(v, "Operations"))]);
        var state = DataListState.Initial with { Filters = [new FilterRule("team", FilterOperator.IsAnyOf, new FilterValue.List(["ops"]))] };
        var cut = Mount(source, pageSize: 2, resolver: resolver, state: state);

        cut.WaitForAssertion(() => Assert.Equal(["ops", "Backend", "Frontend"], Listed(cut)));
        cut.WaitForAssertion(() => Assert.Contains("Operations", cut.Find("[data-slot=filter-remote] li[data-value=ops]").TextContent));
        Assert.True(cut.Find("[data-slot=filter-remote] li[data-value=ops] input[type=checkbox]").HasAttribute("checked"));
    }
}
