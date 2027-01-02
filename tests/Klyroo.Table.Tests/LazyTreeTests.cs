using System.Diagnostics.CodeAnalysis;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The children a tree loads when a row is expanded: once, with a loading line, an error to try again, and nothing left of a load that no longer matters.</summary>
public sealed class LazyTreeTests : TableHarness
{
    private readonly List<int> _calls = [];
    private readonly List<CancellationToken> _tokens = [];
    private readonly Dictionary<int, TaskCompletionSource<IReadOnlyList<Person>>> _pending = [];
    private DataListContext<Person> _context = null!;
    private IRenderedComponent<KlyDataList<Person>> _cut = null!;

    private static Person Child(int id, string name) => new(id, name, "Child", 1m, new(2026, 1, 1));

    // Each load waits for the test to answer it (Answer, Fail).
    private DataListTree<Person> Tree(bool defaultExpanded = false, Func<Person, bool>? hasChildren = null) => new()
    {
        DefaultExpanded = defaultExpanded,
        HasChildren = hasChildren,
        LoadChildrenAsync = (parent, token) =>
        {
            _calls.Add(parent.Item.Id);
            _tokens.Add(token);
            return new ValueTask<IReadOnlyList<Person>>((_pending[parent.Item.Id] = new()).Task);
        },
    };

    // On the thread of the renderer, so that what the list does with the answer is over when the task ends.
    private Task Answer(int id, params Person[] children) => _cut.InvokeAsync(() => _pending[id].SetResult(children));

    private Task Fail(int id) => _cut.InvokeAsync(() => _pending[id].SetException(new InvalidOperationException("offline")));

    private IRenderedComponent<KlyDataList<Person>> MountTree(DataListTree<Person> tree, Action<ComponentParameterCollectionBuilder<KlyDataList<Person>>>? list = null, bool provider = false, bool interactive = true)
    {
        Prepare(interactive);
        return _cut = Mount(t => t.Add(x => x.Tree, tree), list: list, provider: provider, before: b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
            b.CloseComponent();
        });
    }

    private static AngleSharp.Dom.IElement Toggle(IRenderedComponent<KlyDataList<Person>> cut, int id) => cut.Find($"[data-slot=tree-toggle][data-key='{id}']");

    private static string[] Names(IRenderedComponent<KlyDataList<Person>> cut) =>
        [.. cut.FindAll("[data-slot=tree-content]").Select(e => e.TextContent.Trim())];

    [Fact]
    public async Task Expanding_a_row_loads_its_children_once_and_says_so_meanwhile()
    {
        var cut = MountTree(Tree());

        Assert.Empty(_calls);
        Assert.Equal("false", Toggle(cut, 1).GetAttribute("aria-expanded"));
        Assert.False(Toggle(cut, 1).HasAttribute("aria-busy"));

        Toggle(cut, 1).Click();

        Assert.Equal([1], _calls);
        Assert.Equal("true", Toggle(cut, 1).GetAttribute("aria-expanded"));
        Assert.Equal("true", Toggle(cut, 1).GetAttribute("aria-busy"));
        Assert.Equal("Loading the rows under Alice Martin…", cut.Find("[data-slot=tree-status][role=status]").TextContent);
        Assert.True(_context.IsLoadingChildren("1"));

        await Answer(1, Child(10, "Ann"), Child(11, "Abe"));
        cut.WaitForAssertion(() => Assert.Equal(["Alice Martin", "Ann", "Abe", "Bob Chen", "Claire Petit", "David Kim"], Names(cut)));
        Assert.Empty(cut.FindAll("[data-slot=tree-status-row]"));
        Assert.False(Toggle(cut, 1).HasAttribute("aria-busy"));

        Toggle(cut, 1).Click();
        Assert.DoesNotContain("Ann", Names(cut));
        Toggle(cut, 1).Click();
        Assert.Contains("Ann", Names(cut));
        Assert.Equal([1], _calls);
    }

    [Fact]
    public void A_loader_that_answers_at_once_shows_the_children_in_the_same_render()
    {
        var cut = MountTree(new DataListTree<Person> { LoadChildrenAsync = (p, _) => ValueTask.FromResult<IReadOnlyList<Person>>(p.Item.Id < 10 ? [Child(p.Item.Id * 10, p.Item.Name + " junior")] : []) });

        Toggle(cut, 2).Click();

        Assert.Contains("Bob Chen junior", Names(cut));
    }

    [Fact]
    public async Task A_failed_load_shows_an_alert_whose_button_tries_again()
    {
        var logs = new List<string>();
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(logs));
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();

        await Fail(1);

        cut.WaitForAssertion(() => Assert.Contains("Could not load the rows under Alice Martin.", cut.Find("[data-slot=tree-error][role=alert]").TextContent));
        Assert.Equal("offline", _context.ChildrenError("1")?.Message);
        Assert.Contains(logs, l => l.Contains("'1'", StringComparison.Ordinal));
        Assert.False(Toggle(cut, 1).HasAttribute("aria-busy"));
        var retry = cut.Find("[data-slot=tree-retry]");
        Assert.Equal("Try again: Alice Martin", retry.GetAttribute("aria-label"));

        retry.Click();
        cut.WaitForAssertion(() => Assert.Equal([1, 1], _calls));
        Assert.Empty(cut.FindAll("[data-slot=tree-error]"));
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        Assert.Null(_context.ChildrenError("1"));
    }

    [Fact]
    public async Task Expanding_again_after_a_failure_tries_again()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        await Fail(1);
        cut.WaitForElement("[data-slot=tree-error]");

        Toggle(cut, 1).Click();
        Assert.Empty(cut.FindAll("[data-slot=tree-error]"));
        Toggle(cut, 1).Click();

        Assert.Equal([1, 1], _calls);
    }

    [Fact]
    public async Task A_row_without_children_says_so_and_keeps_its_button()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        await Answer(1);

        cut.WaitForAssertion(() => Assert.Equal("No rows under Alice Martin.", cut.Find("[data-slot=tree-status]").TextContent));
        Assert.Equal("true", Toggle(cut, 1).GetAttribute("aria-expanded"));
        Toggle(cut, 1).Click();
        Assert.Empty(cut.FindAll("[data-slot=tree-status]"));
        Assert.Equal("false", Toggle(cut, 1).GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Has_children_leaves_the_chevron_out_of_the_leaves()
    {
        var cut = MountTree(Tree(hasChildren: p => p.Id == 2));

        Assert.Equal("2", Assert.Single(cut.FindAll("[data-slot=tree-toggle]")).GetAttribute("data-key"));
    }

    [Fact]
    public async Task Expand_all_and_the_defaults_load_nothing()
    {
        var cut = MountTree(Tree(defaultExpanded: true));

        Assert.Empty(_calls);
        Assert.Equal(0, _context.TreeBranchCount);
        await cut.InvokeAsync(_context.ExpandAll);
        Assert.Empty(_calls);
        Assert.Equal("false", Toggle(cut, 1).GetAttribute("aria-expanded"));
        Assert.False(_context.AllExpanded);

        // The first press loads, although "expand all" is on.
        Toggle(cut, 1).Click();
        Assert.Equal([1], _calls);
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        // The child has children to load too: it stays closed.
        Assert.Equal("false", Toggle(cut, 10).GetAttribute("aria-expanded"));
        Assert.Equal([1], _calls);
        await cut.InvokeAsync(_context.CollapseAll);
        Assert.DoesNotContain("Ann", Names(cut));
        await cut.InvokeAsync(_context.ExpandAll);
        Assert.Contains("Ann", Names(cut));
        Assert.True(_context.AllExpanded);
        Assert.Equal([1], _calls);
    }

    [Fact]
    public async Task Reload_keeps_the_children_until_the_new_ones_arrive()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));

        var reload = _context.ReloadChildrenAsync("1");
        Assert.Equal([1, 1], _calls);
        Assert.Contains("Ann", Names(cut));
        Assert.Empty(cut.FindAll("[data-slot=tree-status-row]"));
        Assert.Equal("true", Toggle(cut, 1).GetAttribute("aria-busy"));

        await Answer(1, Child(12, "Ada"));
        await reload;
        cut.WaitForAssertion(() => Assert.Contains("Ada", Names(cut)));
        Assert.DoesNotContain("Ann", Names(cut));

        // The component has the same method; an unknown key does nothing.
        await cut.Instance.ReloadChildrenAsync("404");
        Assert.Equal([1, 1], _calls);
    }

    [Fact]
    public async Task The_answer_of_a_replaced_load_is_ignored()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        var first = _pending[1];

        var reload = _context.ReloadChildrenAsync("1");
        Assert.True(_tokens[0].IsCancellationRequested);
        // A loader that does not look at its token.
        await cut.InvokeAsync(() => first.SetResult([Child(10, "Old")]));
        Assert.DoesNotContain("Old", Names(cut));
        Assert.True(_context.IsLoadingChildren("1"));

        await Answer(1, Child(11, "New"));
        await reload;
        cut.WaitForAssertion(() => Assert.Contains("New", Names(cut)));
    }

    [Fact]
    public async Task A_refresh_loads_the_children_of_the_expanded_rows_again()
    {
        var cut = MountTree(Tree(), provider: true);
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        Toggle(cut, 2).Click();
        await Answer(2, Child(20, "Bea"));
        cut.WaitForAssertion(() => Assert.Contains("Bea", Names(cut)));
        Toggle(cut, 2).Click();

        await cut.InvokeAsync(_context.RefreshAsync);

        // The collapsed row waits until it is expanded.
        Assert.Equal([1, 2, 1], _calls);
        Assert.Contains("Ann", Names(cut));
        Toggle(cut, 2).Click();
        Assert.Equal([1, 2, 1, 2], _calls);
    }

    [Fact]
    public async Task Other_rows_drop_the_loaded_children_and_cancel_the_running_loads()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        Toggle(cut, 2).Click();

        cut.Render(p => p.Add(x => x.Items, [new Person(1, "Alice again", "Backend", 1m, new(2026, 1, 1)), new Person(9, "Zoe", "Infra", 1m, new(2026, 1, 1))]));

        Assert.True(_tokens[1].IsCancellationRequested);
        // The row that is still expanded asks for its children again; the ones it had belonged to the old rows.
        cut.WaitForAssertion(() => Assert.Equal([1, 2, 1], _calls));
        Assert.Equal(["Alice again", "Zoe"], Names(cut));
    }

    [Fact]
    public async Task A_page_without_the_row_stops_its_load_and_a_loaded_row_keeps_its_children()
    {
        var cut = MountTree(Tree(), p => p.Add(x => x.State, PersonSchema.DefaultState with { PageSize = 2 }), provider: true);
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        Toggle(cut, 2).Click();

        await cut.InvokeAsync(() => _context.SetState(s => s with { Page = 2 }));
        cut.WaitForAssertion(() => Assert.Equal(["Claire Petit", "David Kim"], Names(cut)));
        Assert.True(_tokens[1].IsCancellationRequested);

        await cut.InvokeAsync(() => _context.SetState(s => s with { Page = 1 }));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));
        Assert.Equal([1, 2, 2], _calls);
    }

    [Fact]
    public async Task Leaving_the_page_cancels_the_loads()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();

        await DisposeComponentsAsync();

        Assert.True(_tokens[0].IsCancellationRequested);
        _pending[1].SetCanceled(Xunit.TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Loaded_children_can_be_selected_and_leave_the_selection_when_they_are_gone()
    {
        IReadOnlySet<string>? keys = null;
        var cut = MountTree(Tree(), p => p.Add(x => x.SelectedKeysChanged, EventCallback.Factory.Create<IReadOnlySet<string>>(this, k => keys = k)));
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"), Child(11, "Abe"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));

        await cut.InvokeAsync(() => { foreach (var node in _context.VisibleTreeNodes().Where(n => n.Depth == 1)) _context.SetSelected(node.Item, true); });
        Assert.Equal(["10", "11"], keys!.Order());

        var reload = _context.ReloadChildrenAsync("1");
        await Answer(1, Child(11, "Abe"));
        await reload;
        cut.WaitForAssertion(() => Assert.Equal(["11"], keys!));
    }

    [Fact]
    public async Task Update_row_replaces_a_loaded_child()
    {
        var cut = MountTree(Tree());
        Toggle(cut, 1).Click();
        await Answer(1, Child(10, "Ann"));
        cut.WaitForAssertion(() => Assert.Contains("Ann", Names(cut)));

        await cut.InvokeAsync(() => Assert.True(cut.Instance.UpdateRow(Child(10, "Anna"))));

        Assert.Contains("Anna", Names(cut));
        Assert.Equal([1], _calls);
    }

    [Fact]
    public void A_static_page_draws_the_chevrons_disabled_and_loads_nothing()
    {
        var cut = MountTree(Tree(), interactive: false);

        Assert.True(Toggle(cut, 1).HasAttribute("disabled"));
        Assert.Equal("false", Toggle(cut, 1).GetAttribute("aria-expanded"));
        Assert.Empty(_calls);
    }

    [Fact]
    public void Loading_children_needs_a_row_key()
    {
        Prepare();
        var schema = DataListSchema.For<Person>(s => s.Field(p => p.Name, f => f.Key("name").Sortable()));

        var error = Assert.Throws<InvalidOperationException>(() => Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, schema).Add(x => x.UrlSync, false).Add(x => x.Items, People())
            .AddChildContent<KlyDataListTable<Person>>(t => t.Add(x => x.Tree, Tree()).AddChildContent(b =>
            {
                var c = 0;
                Column(b, ref c, "name", "Name");
            }))));

        Assert.Contains("RowKey", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_headless_tree_tells_loaded_rows_from_rows_to_load()
    {
        var people = People();
        var tree = new DataListTree<Person>
        {
            Children = p => p.Id == 1 ? [Child(10, "Ann")] : p.Id == 2 ? [] : null,
            LoadChildrenAsync = (_, _) => ValueTask.FromResult<IReadOnlyList<Person>>([]),
        };

        var (roots, _) = tree.BuildTree(people, PersonSchema);

        Assert.True(roots[0] is { ChildrenLoaded: true, HasChildren: true });
        Assert.True(roots[1] is { ChildrenLoaded: true, HasChildren: false });
        Assert.True(roots[2] is { ChildrenLoaded: false, HasChildren: true });
        Assert.Empty(roots[2].Children);
        Assert.Throws<InvalidOperationException>(() => new DataListTree<Person>().BuildTree(people, PersonSchema));
    }
}

/// <summary>Keeps the formatted messages the library logs.</summary>
public sealed class ListLoggerFactory(List<string> messages) : ILoggerFactory, ILogger
{
    public void AddProvider(ILoggerProvider provider) { }

    public ILogger CreateLogger(string categoryName) => this;

    public void Dispose() { }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    [SuppressMessage("Design", "CA1062", Justification = "The logging extensions give the formatter.")]
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (messages) messages.Add(formatter(state, exception));
    }
}
