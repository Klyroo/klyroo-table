using Bunit;
using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

public sealed class RemoteCountTests : TableHarness
{
    [Fact]
    public async Task Counts_that_arrive_after_the_search_changed_are_not_kept_for_the_new_search()
    {
        Prepare();
        var schema = DataListSchema.For<Person>(s => s
            .RowKey(p => p.Id)
            .Search(p => p.Name)
            .Field(p => p.Name, f => f.Key("name").Sortable())
            .Field(p => p.Team, f => f.Key("team").Filter(DataListFilter.Option()
                .WithRemoteOptions((_, _) => ValueTask.FromResult(new DataListOptionsPage([new("Backend", "Backend"), new("Frontend", "Frontend")])))
                .WithFacets())));
        var rows = People().ToList();
        var pending = new Queue<TaskCompletionSource<DataListResult<Person>>>();
        DataListProvider<Person> provider = (request, _) =>
        {
            // The counts of the values a remote editor loaded wait for the test; the pages load at once.
            if (request.Facets is [{ Values.Count: > 0 }])
            {
                var counted = new TaskCompletionSource<DataListResult<Person>>(TaskCreationOptions.RunContinuationsAsynchronously);
                pending.Enqueue(counted);
                return new ValueTask<DataListResult<Person>>(counted.Task);
            }
            return ValueTask.FromResult(schema.ExecuteInMemory(rows, request));
        };
        DataListContext<Person>? context = null;
        var cut = Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, schema)
            .Add(x => x.Provider, provider)
            .Add(x => x.UrlSync, false)
            .AddChildContent<CaptureContext>(c => c.Add(x => x.OnContext, ctx => context = ctx)));
        cut.WaitForAssertion(() => Assert.NotNull(context?.LoadedState));

        // Counted under no search, and answered only once the user searched for Alice and the editor asked for the counts of other values under that search.
        var first = cut.InvokeAsync(() => context!.LoadCountsAsync("team", ["Backend"], CancellationToken.None));
        Assert.Single(pending);
        await cut.InvokeAsync(() => context!.SetState(s => s with { Search = "Alice" }));
        cut.WaitForAssertion(() => Assert.Equal("Alice", context!.LoadedState!.Search));
        var second = cut.InvokeAsync(() => context!.LoadCountsAsync("team", ["Frontend"], CancellationToken.None));
        Assert.Equal(2, pending.Count);
        pending.Dequeue().SetResult(new DataListResult<Person>([], 4, null, [new DataListFacetResult("team", [new DataListFacetOption("Backend", 2)])]));
        await first;
        pending.Dequeue().SetResult(new DataListResult<Person>([], 1, null, [new DataListFacetResult("team", [])]));
        await second;

        // One Backend row matches "Alice": the count of the result on screen, not the 2 counted before the search.
        Assert.Equal(1, context!.CountOf("team", "Backend"));
        Assert.Equal(0, context.CountOf("team", "Frontend"));
    }
}
