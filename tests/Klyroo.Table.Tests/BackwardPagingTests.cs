using Bunit;
using Klyroo.Query;
using Klyroo.Table;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Backward cursor paging (<see cref="KlyDataList{TItem}.BackwardPaging"/>): the page before the rows on screen, under the URL key <c>cb</c>.</summary>
public sealed class BackwardPagingTests : BunitContext
{
    public sealed record Ticket(int Id, string Title);

    private static readonly DataListSchema<Ticket> Schema = DataListSchema.For<Ticket>(s => s
        .RowKey(t => t.Id)
        .Field(t => t.Id, f => f.Key("id").Sortable())
        .Field(t => t.Title, f => f.Key("title").Sortable())
        .DefaultSort(t => t.Id));

    private static readonly Ticket[] Tickets = [.. Enumerable.Range(1, 30).Select(i => new Ticket(i, $"T{i}"))];

    public BackwardPagingTests()
    {
        Services.AddKlyrooTable();
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private static DataListController<Ticket> Controller(bool backward = true) =>
        new(Schema, DataListController<Ticket>.CreateProvider(Schema, Tickets, null, null, null)) { PagingMode = DataListPagingMode.Cursor, BackwardPaging = backward };

    // The cursor after the first page of ten: what the address holds on the second page.
    private static async Task<string> SecondPageCursor()
    {
        using var controller = Controller(backward: false);
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        return controller.NextCursor!;
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<KlyDataList<Ticket>> RenderList(bool backward, string? urlKey = null, Action<DataListState>? changed = null) =>
        Render<KlyDataList<Ticket>>(p => p
            .Add(x => x.StateChanged, changed ?? (_ => { }))
            .Add(x => x.Schema, Schema)
            .Add(x => x.Items, Tickets)
            .Add(x => x.PagingMode, DataListPagingMode.Cursor)
            .Add(x => x.BackwardPaging, backward)
            .Add(x => x.UrlKey, urlKey)
            .AddChildContent<KlyDataListTable<Ticket>>(t => t
                .AddChildContent<KlyDataListFieldColumn<Ticket>>(c => c.Add(x => x.Field, "title").Add(x => x.Title, "Title")))
            .AddChildContent<KlyDataListInfiniteLoader<Ticket>>(l => l.Add(x => x.Auto, false)));

    private static IReadOnlyList<string> Titles(IRenderedComponent<KlyDataList<Ticket>> cut) =>
        [.. cut.FindAll("tbody tr").Select(r => r.TextContent.Trim())];

    private static IEnumerable<string> Range(int from, int to) => Enumerable.Range(from, to - from + 1).Select(i => $"T{i}");

    [Fact]
    public async Task The_page_before_the_rows_on_screen_is_asked_for_backward_and_appends_forward()
    {
        var cursor = await SecondPageCursor();
        using var controller = Controller();
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10, Cursor = cursor }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(Enumerable.Range(11, 10), controller.Rows.Select(t => t.Id));
        Assert.True(controller.HasPrevious);

        var previousCursor = controller.PreviousCursor;
        var previous = controller.PreviousPageState(controller.LoadedState!)!;
        // The state says it plainly: no cursor, the cursor of the first row on screen as Before, nothing added to either.
        Assert.Null(previous.Cursor);
        Assert.Equal(previousCursor, previous.Before);
        Assert.Equal(controller.Result!.PreviousCursor, previous.Before);
        await controller.LoadAsync(previous, cancellationToken: Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(Enumerable.Range(1, 10), controller.Rows.Select(t => t.Id));
        var paging = Assert.IsType<DataListPaging.Cursor>(controller.LoadedRequest!.Paging);
        Assert.True(paging.FromEnd);
        Assert.Equal(previousCursor, paging.Before);
        Assert.Null(paging.After);
        Assert.Null(controller.LoadedState!.Cursor);
        // The first page: nothing comes before it.
        Assert.False(controller.HasPrevious);
        Assert.Null(controller.PreviousPageState(controller.LoadedState!));

        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(Enumerable.Range(1, 20), controller.Rows.Select(t => t.Id));
    }

    [Fact]
    public async Task Without_backward_paging_the_controller_offers_no_previous_page_and_drops_a_backward_cursor()
    {
        var cursor = await SecondPageCursor();
        using var backward = Controller();
        await backward.LoadAsync(DataListState.Initial with { PageSize = 10, Cursor = cursor }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        var previous = backward.PreviousPageState(backward.LoadedState!)!;

        using var controller = Controller(backward: false);
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10, Cursor = cursor }, cancellationToken: Xunit.TestContext.Current.CancellationToken);

        // The source gives the cursor; the controller does not offer it.
        Assert.NotNull(controller.Result!.PreviousCursor);
        Assert.False(controller.HasPrevious);
        Assert.Null(controller.PreviousCursor);
        Assert.Null(controller.PreviousPageState(controller.LoadedState!));
        Assert.Null(controller.Normalize(previous).Before);
        Assert.Null(controller.Normalize(previous).Cursor);
    }

    [Fact]
    public async Task By_default_the_loader_has_no_previous_control_and_the_address_keeps_its_keys()
    {
        var cursor = await SecondPageCursor();
        Navigation.NavigateTo("/?ps=10&c=" + Uri.EscapeDataString(cursor) + "&cb=other");

        var cut = RenderList(backward: false);

        cut.WaitForAssertion(() => Assert.Equal(Range(11, 20), Titles(cut)));
        Assert.Empty(cut.FindAll("[data-slot=cursor-previous]"));
        Assert.Single(cut.FindAll("[data-slot=cursor-reset]"));

        // cb is not a key of the list: going back to the start leaves it alone.
        cut.Find("[data-slot=cursor-reset]").Click();
        cut.WaitForAssertion(() => Assert.Equal(Range(1, 10), Titles(cut)));
        Assert.Contains("cb=other", Navigation.Uri);
        Assert.DoesNotContain("c=", Navigation.Uri.Replace("cb=", "", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_previous_control_shows_the_page_before_and_writes_it_under_cb()
    {
        var cursor = await SecondPageCursor();
        Navigation.NavigateTo("/?ps=10&c=" + Uri.EscapeDataString(cursor));

        var states = new List<DataListState>();
        var cut = RenderList(backward: true, changed: states.Add);
        cut.WaitForAssertion(() => Assert.Equal(Range(11, 20), Titles(cut)));
        var firstRow = cut.Instance.Controller!.Result!.PreviousCursor;

        var previous = cut.Find("[data-slot=cursor-previous]");
        Assert.Equal("Previous page", previous.TextContent.Trim());
        previous.Click();

        cut.WaitForAssertion(() => Assert.Equal(Range(1, 10), Titles(cut)));
        var query = new Uri(Navigation.Uri).Query;
        Assert.Contains("cb=", query);
        Assert.DoesNotContain("&c=", query);
        Assert.DoesNotContain("?c=", query);
        Assert.DoesNotContain("%02", query);
        // The state the app sees carries the page in Before, and its cursor is empty: no mark, no wrapped value.
        var state = cut.Instance.Controller!.LoadedState!;
        Assert.Null(state.Cursor);
        Assert.Equal(firstRow, state.Before);
        Assert.Contains("cb=" + Uri.EscapeDataString(firstRow!), query);
        Assert.Contains(states, s => s.Before == firstRow && s.Cursor is null);
        Assert.All(states, s => Assert.True(s.Cursor is null || s.Cursor == cursor, s.Cursor));
        // The first page: no page before it, and the way back to the start is still there for the address it holds.
        Assert.Empty(cut.FindAll("[data-slot=cursor-previous]"));
        Assert.Single(cut.FindAll("[data-slot=cursor-reset]"));

        // A sort from the header starts again from the first rows, without either cursor.
        cut.FindAll("thead th button").Single(b => b.TextContent.Trim().StartsWith("Title", StringComparison.Ordinal)).Click();
        cut.WaitForAssertion(() => Assert.Contains("s=title", Navigation.Uri));
        cut.WaitForAssertion(() => Assert.Equal("T1", Titles(cut)[0]));
        Assert.DoesNotContain("cb=", Navigation.Uri);
        Assert.Null(cut.Instance.Controller!.LoadedState!.Before);
    }

    [Fact]
    public async Task An_address_with_cb_opens_on_the_page_before_that_row_under_the_prefix_of_the_list()
    {
        // The cursor of the row 20 (the last row of the second page) as a before cursor: rows 10 to 19.
        using var controller = Controller(backward: false);
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10, Cursor = await SecondPageCursor() }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        var lastOfSecond = controller.NextCursor!;
        Navigation.NavigateTo("/?t.ps=10&t.cb=" + Uri.EscapeDataString(lastOfSecond));

        var cut = RenderList(backward: true, urlKey: "t");

        cut.WaitForAssertion(() => Assert.Equal(Range(10, 19), Titles(cut)));
        Assert.Equal(lastOfSecond, cut.Instance.Controller!.LoadedState!.Before);
        Assert.Null(cut.Instance.Controller.LoadedState.Cursor);
        Assert.Single(cut.FindAll("[data-slot=cursor-previous]"));
    }

    [Fact]
    public async Task A_static_render_links_the_previous_page()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        var cursor = await SecondPageCursor();
        Navigation.NavigateTo("/?ps=10&c=" + Uri.EscapeDataString(cursor));

        var cut = RenderList(backward: true);

        cut.WaitForAssertion(() => Assert.Equal(Range(11, 20), Titles(cut)));
        var href = cut.Find("a[data-slot=cursor-previous]").GetAttribute("href")!;
        Assert.Contains("cb=", href);
        Assert.Contains("ps=10", href);
        Assert.DoesNotContain("c=" + Uri.EscapeDataString(cursor), href);
    }
}
