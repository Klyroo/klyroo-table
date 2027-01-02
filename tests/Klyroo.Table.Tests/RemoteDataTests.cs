using System.Collections;
using System.Linq.Expressions;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>What a list over a provider does with rows it does not hold: the ticked rows of other pages, and the totals of every matching row.</summary>
public sealed class RemoteDataTests : TableHarness
{
    private DataListContext<Person> _context = null!;
    private IReadOnlySet<string>? _keys;
    private List<Person> _rows = [.. People()];
    private Func<DataListResult<Person>, DataListResult<Person>> _answer = result => result;

    private void Capture(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
    {
        b.OpenComponent<CaptureContext>(0);
        b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
        b.CloseComponent();
    }

    // Two rows per page, sorted by name: Alice and Bob, then Claire and David.
    private IRenderedComponent<KlyDataList<Person>> MountRemote(
        DataListSelectionScope scope = DataListSelectionScope.AcrossPages,
        Action<ComponentParameterCollectionBuilder<KlyDataList<Person>>>? list = null,
        Action<ComponentParameterCollectionBuilder<KlyDataListTable<Person>>>? table = null,
        Action<Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder>? columns = null)
    {
        Prepare();
        return Render<KlyDataList<Person>>(p =>
        {
            p.Add(x => x.Schema, PersonSchema).Add(x => x.UrlSync, false).Add(x => x.SelectionScope, scope).Add(x => x.State, PersonSchema.DefaultState with { PageSize = 2 });
            p.Add(x => x.Provider, (DataListRequest request, CancellationToken _) => ValueTask.FromResult(_answer(PersonSchema.ExecuteInMemory(_rows, request))));
            p.Add(x => x.SelectedKeysChanged, EventCallback.Factory.Create<IReadOnlySet<string>>(this, k => _keys = k));
            list?.Invoke(p);
            p.AddChildContent<KlyDataListTable<Person>>(t =>
            {
                table?.Invoke(t);
                t.AddChildContent(b =>
                {
                    Capture(b);
                    if (columns is not null) { columns(b); return; }
                    var c = 100;
                    Column(b, ref c, "name", "Name");
                    Column(b, ref c, "salary", "Salary", (cb, s) => cb.AddComponentParameter(s, nameof(KlyDataListFieldColumn<Person>.Summary), DataListSummaryKind.Sum), "N0");
                });
            });
        });
    }

    private Task Change(IRenderedComponent<KlyDataList<Person>> cut, Func<DataListState, DataListState> change) => cut.InvokeAsync(() => _context.SetState(change));

    private Task Tick(IRenderedComponent<KlyDataList<Person>> cut, int row) => cut.InvokeAsync(() => _context.SetSelected(_context.Rows[row], true));

    [Fact]
    public async Task Ticked_rows_stay_ticked_on_other_pages_and_sorts()
    {
        var cut = MountRemote();
        await Tick(cut, 0);
        await Change(cut, s => s with { Page = 2 });
        await Tick(cut, 0);

        Assert.Equal(["1", "3"], _context.SelectedKeys.Order());
        // The rows of the other page are kept too: an action and an export get them.
        Assert.Equal(["Alice Martin", "Claire Petit"], _context.SelectedItems.Select(p => p.Name));

        await Change(cut, s => _context.NextSort(s, "salary"));
        Assert.Equal(2, _context.SelectedCount);
        await Change(cut, s => s with { Page = 1 });
        await cut.InvokeAsync(_context.RefreshAsync);
        Assert.Equal(["1", "3"], _keys!.Order());
    }

    [Theory]
    [InlineData(DataListSelectionScope.Auto)]
    [InlineData(DataListSelectionScope.Page)]
    public async Task Without_the_option_a_provider_keeps_the_rows_of_the_page(DataListSelectionScope scope)
    {
        var cut = MountRemote(scope);
        await Tick(cut, 0);
        await Change(cut, s => s with { Page = 2 });

        Assert.Equal(0, _context.SelectedCount);
    }

    [Fact]
    public async Task Another_search_keeps_only_the_ticked_rows_it_shows()
    {
        var cut = MountRemote();
        await Tick(cut, 0);
        await Tick(cut, 1);
        await Change(cut, s => s with { Page = 2 });

        await Change(cut, s => s with { Search = "Backend", Page = 1 });

        Assert.Equal(["Alice Martin", "Claire Petit"], _context.Rows.Select(p => p.Name));
        Assert.Equal(["1"], _keys!);
    }

    [Fact]
    public async Task Keys_given_by_the_page_stay_until_their_rows_are_loaded()
    {
        var cut = MountRemote(list: p => p.Add(x => x.SelectedKeys, new HashSet<string> { "1", "4" }));

        Assert.Equal(["1", "4"], _context.SelectedKeys.Order());
        Assert.Equal(["Alice Martin"], _context.SelectedItems.Select(p => p.Name));

        await Change(cut, s => s with { Page = 2 });
        Assert.Equal(["Alice Martin", "David Kim"], _context.SelectedItems.Select(p => p.Name).Order());
    }

    [Fact]
    public async Task A_refresh_gives_the_ticked_rows_their_new_data()
    {
        var cut = MountRemote();
        await Tick(cut, 0);
        _rows = [.. _rows.Select(p => p.Id == 1 ? p with { Salary = 1m } : p)];

        await cut.InvokeAsync(_context.RefreshAsync);

        Assert.Equal(1m, _context.SelectedItems.Single().Salary);
    }

    [Fact]
    public async Task Another_query_forgets_the_rows_of_the_old_one()
    {
        Prepare();
        IRenderedComponent<KlyDataList<Person>> Mount() => Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, PersonSchema).Add(x => x.UrlSync, false).Add(x => x.Selectable, true).Add(x => x.SelectionScope, DataListSelectionScope.AcrossPages)
            .Add(x => x.State, PersonSchema.DefaultState with { PageSize = 2 }).Add(x => x.Queryable, new DatabaseQuery<Person>(_rows.AsQueryable()))
            .AddChildContent<KlyDataListTable<Person>>(t => t.AddChildContent(b =>
            {
                Capture(b);
                var c = 100;
                Column(b, ref c, "name", "Name");
            })));
        var cut = Mount();
        cut.WaitForAssertion(() => Assert.Equal(2, _context.Rows.Count));
        await Tick(cut, 0);
        await Change(cut, s => s with { Page = 2 });
        Assert.Equal(1, _context.SelectedCount);

        cut.Render(p => p.Add(x => x.Queryable, new DatabaseQuery<Person>(_rows.Where(r => r.Id > 1).AsQueryable())));

        cut.WaitForAssertion(() => Assert.Equal(0, _context.SelectedCount));
    }

    private static string Footer(IRenderedComponent<KlyDataList<Person>> cut, string key, string scope = "filtered") =>
        cut.Find($"tr[data-slot=summary-footer-row][data-scope={scope}] [data-key={key}]").TextContent.Trim();

    [Fact]
    public async Task The_footer_shows_the_totals_that_came_with_the_page()
    {
        _answer = r => r with { Summaries = new Dictionary<string, DataListSummaryEntry> { ["salary"] = DataListSummaryEntry.FromNumber(413_000m) } };
        var cut = MountRemote();

        Assert.Equal(413_000m.ToString("N0"), Footer(cut, "salary"));
        await Change(cut, s => s with { Page = 2 });
        Assert.Equal(413_000m.ToString("N0"), Footer(cut, "salary"));
    }

    [Fact]
    public void Texts_and_counts_show_without_the_format_of_the_column()
    {
        _answer = r => r with
        {
            Summaries = new Dictionary<string, DataListSummaryEntry> { ["salary"] = DataListSummaryEntry.FromCount(1234), ["team"] = DataListSummaryEntry.FromText("3 teams") },
        };
        // No column declares a summary: the ones of the result are enough.
        var cut = MountRemote(columns: b =>
        {
            var c = 100;
            Column(b, ref c, "name", "Name");
            Column(b, ref c, "team", "Team");
            Column(b, ref c, "salary", "Salary", format: "C2");
        });

        Assert.Equal(1234.ToString("N0"), Footer(cut, "salary"));
        Assert.Equal("3 teams", Footer(cut, "team"));
    }

    [Fact]
    public void The_total_of_a_page_is_never_shown_as_the_total()
    {
        var logs = new List<string>();
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logs));
        Services.AddSingleton(new MissingServerWarning(() => "Development"));
        var cut = MountRemote(table: t => t.Add(x => x.Summaries, new DataListSummaries<Person> { Scopes = [DataListSummaryScope.Filtered, DataListSummaryScope.Page] }));

        Assert.Equal("", Footer(cut, "salary"));
        // The page is what the page row says it is.
        Assert.Equal(_context.Rows.Sum(p => p.Salary).ToString("N0"), Footer(cut, "salary", "page"));
        cut.Render(p => p.Add(x => x.Density, DataListDensity.Compact));
        Assert.Contains("salary", Assert.Single(logs, l => l.Contains("DataListResult.Summaries", StringComparison.Ordinal)), StringComparison.Ordinal);
    }

    [Fact]
    public void Outside_development_nothing_is_logged()
    {
        var logs = new List<string>();
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logs));
        Services.AddSingleton(new MissingServerWarning(() => "Production"));

        var cut = MountRemote();

        Assert.Equal("", Footer(cut, "salary"));
        Assert.DoesNotContain(logs, l => l.Contains("DataListResult.Summaries", StringComparison.Ordinal));
    }

    [Fact]
    public void A_source_that_returns_every_row_is_added_up()
    {
        var cut = MountRemote(list: p => p.Add(x => x.PagingMode, DataListPagingMode.None));

        Assert.Equal(People().Sum(p => p.Salary).ToString("N0"), Footer(cut, "salary"));
    }

    [Fact]
    public void A_resolver_wins_and_the_result_fills_what_it_leaves_out()
    {
        _answer = r => r with
        {
            Summaries = new Dictionary<string, DataListSummaryEntry> { ["salary"] = DataListSummaryEntry.FromNumber(1m), ["name"] = DataListSummaryEntry.FromText("4 people") },
        };
        var cut = MountRemote(table: t => t.Add(x => x.Summaries, new DataListSummaries<Person>
        {
            ResolveAsync = _ => ValueTask.FromResult<IReadOnlyDictionary<string, DataListSummaryValue>>(new Dictionary<string, DataListSummaryValue> { ["salary"] = 2m }),
        }));

        cut.WaitForAssertion(() => Assert.Equal("2", Footer(cut, "salary")));
        Assert.EndsWith("4 people", Footer(cut, "name"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_resolver_that_has_not_answered_yet_is_not_a_missing_total()
    {
        var logs = new List<string>();
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logs));
        Services.AddSingleton(new MissingServerWarning(() => "Development"));
        var answer = new TaskCompletionSource<IReadOnlyDictionary<string, DataListSummaryValue>>();
        var cut = MountRemote(table: t => t.Add(x => x.Summaries, new DataListSummaries<Person> { ResolveAsync = _ => new(answer.Task) }));

        await cut.InvokeAsync(() => answer.SetResult(new Dictionary<string, DataListSummaryValue> { ["salary"] = 2m }));

        cut.WaitForAssertion(() => Assert.Equal("2", Footer(cut, "salary")));
        Assert.DoesNotContain(logs, l => l.Contains("DataListResult.Summaries", StringComparison.Ordinal));
    }

    [Fact]
    public void A_resolver_that_throws_is_logged_and_leaves_the_totals_of_the_result()
    {
        var logs = new List<string>();
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logs));
        _answer = r => r with { Summaries = new Dictionary<string, DataListSummaryEntry> { ["salary"] = DataListSummaryEntry.FromNumber(1m) } };

        var cut = MountRemote(table: t => t.Add(x => x.Summaries, new DataListSummaries<Person> { ResolveAsync = _ => throw new InvalidOperationException("offline") }));

        cut.WaitForAssertion(() => Assert.Equal("1", Footer(cut, "salary")));
        Assert.Contains(logs, l => l.Contains("could not be resolved", StringComparison.Ordinal));
        Assert.False(cut.Find("tfoot").HasAttribute("aria-busy"));
    }

    [Fact]
    public async Task Load_more_keeps_the_totals_of_the_first_page()
    {
        var first = true;
        _answer = r =>
        {
            var answer = first ? r with { Summaries = new Dictionary<string, DataListSummaryEntry> { ["salary"] = DataListSummaryEntry.FromNumber(9m) } } : r;
            first = false;
            return answer;
        };
        var cut = MountRemote(list: p => p.Add(x => x.PagingMode, DataListPagingMode.Cursor));

        await cut.InvokeAsync(_context.LoadMoreAsync);

        Assert.Equal(4, _context.Rows.Count);
        Assert.Equal("9", Footer(cut, "salary"));
    }

    // A queryable the list takes for one of a database: it refuses an AsQueryable() over a list.
    internal sealed class DatabaseQuery<T>(IQueryable<T> rows) : IOrderedQueryable<T>, IQueryProvider
    {
        public Type ElementType => typeof(T);
        public Expression Expression => rows.Expression;
        public IQueryProvider Provider => this;
        public IQueryable CreateQuery(Expression expression) => rows.Provider.CreateQuery(expression);
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new DatabaseQuery<TElement>(rows.Provider.CreateQuery<TElement>(expression));
        public object? Execute(Expression expression) => rows.Provider.Execute(expression);
        public TResult Execute<TResult>(Expression expression) => rows.Provider.Execute<TResult>(expression);
        public IEnumerator<T> GetEnumerator() => rows.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
