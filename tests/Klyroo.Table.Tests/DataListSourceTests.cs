using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A list that takes its schema, its rows and the news of their changes from one object.</summary>
public sealed class DataListSourceTests : TableHarness
{
    private readonly List<Person> _rows = [.. People()];

    // An app's own source: nothing but the two members it must have.
    private sealed class MinimalSource(IReadOnlyList<Person> rows) : IDataListSource<Person>
    {
        public DataListSchema<Person> Schema => PersonSchema;

        public ValueTask<DataListResult<Person>> LoadAsync(DataListRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(PersonSchema.ExecuteInMemory(rows, request));
    }

    private IRenderedComponent<KlyDataList<Person>> Mount(IDataListSource<Person> source, bool interactive = true, Action<ComponentParameterCollectionBuilder<KlyDataList<Person>>>? list = null)
    {
        Prepare(interactive);
        return Render<KlyDataList<Person>>(p =>
        {
            p.Add(x => x.Source, source).Add(x => x.UrlSync, false);
            list?.Invoke(p);
            p.AddChildContent<KlyDataListTable<Person>>(t => t.AddChildContent(b =>
            {
                var c = 0;
                Column(b, ref c, "name", "Name");
            }));
        });
    }

    private static string[] Names(IRenderedComponent<KlyDataList<Person>> cut) => [.. cut.FindAll("tbody tr td:first-child").Select(c => c.TextContent.Trim())];

    [Fact]
    public void A_source_brings_its_schema()
    {
        var cut = Mount(new MinimalSource(_rows));

        Assert.Equal(["Alice Martin", "Bob Chen", "Claire Petit", "David Kim"], Names(cut));
    }

    [Fact]
    public void A_change_from_any_thread_loads_the_page_again()
    {
        var source = DataListSource.FromItems(PersonSchema, _rows);
        var cut = Mount(source);

        _rows.Add(new Person(5, "Adam Ross", "Infra", 1m, default));
        new Thread(source.NotifyChanged).Start();

        cut.WaitForAssertion(() => Assert.Equal("Adam Ross", Names(cut)[0]));
    }

    [Fact]
    public async Task Changes_during_a_load_make_one_more_load()
    {
        var loads = 0;
        TaskCompletionSource? gate = null;
        var source = new DataListSource<Person>(PersonSchema, async (request, _) =>
        {
            loads++;
            if (gate is { } wait) await wait.Task;
            return PersonSchema.ExecuteInMemory(_rows, request);
        });
        var cut = Mount(source);
        Assert.Equal(1, loads);

        var first = gate = new TaskCompletionSource();
        source.NotifyChanged();
        for (var i = 0; i < 5; i++) source.NotifyChanged();
        Assert.Equal(2, loads);
        gate = null;
        _rows.RemoveAt(0);
        await cut.InvokeAsync(first.SetResult);

        cut.WaitForAssertion(() => Assert.Equal(3, loads));
        cut.WaitForAssertion(() => Assert.Equal("Bob Chen", Names(cut)[0]));
    }

    [Fact]
    public async Task A_failed_load_does_not_stop_the_list_from_following_its_source()
    {
        var fail = false;
        var source = new DataListSource<Person>(PersonSchema, (request, _) => fail ? throw new InvalidOperationException("down") : ValueTask.FromResult(PersonSchema.ExecuteInMemory(_rows, request)));
        var cut = Mount(source);

        fail = true;
        await cut.InvokeAsync(source.NotifyChanged);
        Assert.Equal(4, Names(cut).Length);
        fail = false;
        _rows.RemoveAt(0);
        await cut.InvokeAsync(source.NotifyChanged);

        cut.WaitForAssertion(() => Assert.Equal(3, Names(cut).Length));
    }

    [Fact]
    public async Task Another_source_replaces_the_rows_and_the_first_is_let_go()
    {
        var loads = 0;
        var first = new DataListSource<Person>(PersonSchema, (request, _) => { loads++; return ValueTask.FromResult(PersonSchema.ExecuteInMemory(_rows, request)); });
        var cut = Mount(first);

        cut.Render(p => p.Add(x => x.Source, DataListSource.FromItems(PersonSchema, _rows[..1])));
        Assert.Equal(["Alice Martin"], Names(cut));
        await cut.InvokeAsync(first.NotifyChanged);

        Assert.Equal(1, loads);
        await DisposeComponentsAsync();
        first.NotifyChanged();
        Assert.Equal(1, loads);
    }

    [Fact]
    public void A_static_page_shows_the_rows_and_follows_nothing()
    {
        var subscribed = false;
        var cut = Mount(new WatchedSource(_rows, () => subscribed = true), interactive: false);

        Assert.Equal(4, Names(cut).Length);
        Assert.False(subscribed);
    }

    private sealed class WatchedSource(IReadOnlyList<Person> rows, Action subscribed) : IDataListSource<Person>
    {
        public DataListSchema<Person> Schema => PersonSchema;

        public ValueTask<DataListResult<Person>> LoadAsync(DataListRequest request, CancellationToken cancellationToken) => ValueTask.FromResult(PersonSchema.ExecuteInMemory(rows, request));

        public event Action? Changed { add => subscribed(); remove { } }
    }

    [Fact]
    public void A_list_takes_one_source() =>
        Assert.Contains("not several", Assert.Throws<InvalidOperationException>(() => Mount(new MinimalSource(_rows), list: p => p.Add(x => x.Items, _rows))).Message);

    [Fact]
    public async Task A_query_is_created_for_each_load()
    {
        var created = 0;
        var source = DataListSource.FromQueryable(PersonSchema, () => { created++; return new RemoteDataTests.DatabaseQuery<Person>(_rows.AsQueryable()); }, SynchronousDataListQueryExecutor.Instance);
        using var controller = new DataListController<Person>(source.Schema, source.LoadAsync);

        await controller.LoadAsync(PersonSchema.DefaultState, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.RefreshAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(4, controller.Rows.Count);
        Assert.Equal(2, created);
    }

    private sealed class Context(List<string> log) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            log.Add("disposed");
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public async Task A_context_lives_for_one_load_also_when_the_load_fails()
    {
        var log = new List<string>();
        var fails = false;
        var source = DataListSource.FromQueryable(
            PersonSchema,
            () => { log.Add("created"); return new Context(log); },
            _ => fails ? throw new InvalidOperationException("offline") : new RemoteDataTests.DatabaseQuery<Person>(_rows.AsQueryable()),
            SynchronousDataListQueryExecutor.Instance);
        using var controller = new DataListController<Person>(source.Schema, source.LoadAsync);

        await controller.LoadAsync(PersonSchema.DefaultState, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(4, controller.Rows.Count);
        Assert.Equal(["created", "disposed"], log);

        fails = true;
        await controller.RefreshAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Equal("offline", controller.Error?.Message);
        Assert.Equal(["created", "disposed", "created", "disposed"], log);
    }

    [Fact]
    public async Task A_caller_can_stop_a_load_and_the_rows_on_screen_stay()
    {
        var answers = new Queue<TaskCompletionSource<DataListResult<Person>>>();
        using var controller = new DataListController<Person>(PersonSchema, async (_, token) =>
        {
            var answer = new TaskCompletionSource<DataListResult<Person>>();
            answers.Enqueue(answer);
            return await answer.Task.WaitAsync(token);
        });
        var first = controller.LoadAsync(PersonSchema.DefaultState, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        answers.Dequeue().SetResult(PersonSchema.ExecuteInMemory(_rows, PersonSchema.DefaultState.ToRequest()));
        await first;

        using var stop = new CancellationTokenSource();
        var second = controller.RefreshAsync(stop.Token);
        Assert.True(controller.IsLoading);
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);

        Assert.False(controller.IsLoading);
        Assert.False(controller.HasError);
        Assert.Equal(4, controller.Rows.Count);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.LoadAsync(PersonSchema.DefaultState, cancellationToken: stop.Token));
    }

    [Fact]
    public void A_schema_that_is_not_the_one_of_the_source_is_an_error()
    {
        var other = DataListSchema.For<Person>(s => s.RowKey(p => p.Id).Field(p => p.Name));
        Assert.Contains("another schema", Assert.Throws<InvalidOperationException>(() => Mount(new MinimalSource(_rows), list: p => p.Add(x => x.Schema, other))).Message, StringComparison.Ordinal);
        Mount(new MinimalSource(_rows), list: p => p.Add(x => x.Schema, PersonSchema));
    }
}
