using System.Globalization;
using System.Runtime.CompilerServices;
using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Cursor paging ("load more") appends each page to the rows already on screen, without reading the key of every earlier row again.</summary>
public sealed class CursorPagingTests
{
    public sealed record Ticket(int Id, string Title, string? Owner);

    [Fact]
    public async Task Appending_cursor_pages_reads_the_key_of_each_row_once()
    {
        var reads = new StrongBox<int>();
        var schema = DataListSchema.For<Ticket>(s => s.RowKey(t => CountRead(reads, t.Id)));
        Ticket[] all = [.. Enumerable.Range(1, 100).Select(i => new Ticket(i, $"T{i}", null))];
        DataListProvider<Ticket> provider = (request, _) =>
        {
            var paging = (DataListPaging.Cursor)request.Paging;
            var start = paging.After is { } after ? int.Parse(after, CultureInfo.InvariantCulture) : 0;
            var page = all.Skip(start).Take(paging.Take).ToList();
            var next = start + page.Count < all.Length ? (start + page.Count).ToString(CultureInfo.InvariantCulture) : null;
            return ValueTask.FromResult(new DataListResult<Ticket>(page, all.Length, next));
        };
        using var controller = new DataListController<Ticket>(schema, provider) { PagingMode = DataListPagingMode.Cursor };

        await controller.LoadAsync(DataListState.Initial with { PageSize = 10 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        for (var i = 0; i < 5; i++) await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(60, controller.Rows.Count);
        Assert.Equal(Enumerable.Range(1, 60), controller.Rows.Select(t => t.Id));
        // The ten rows of the first page once, then the ten of each new page: not every row on screen again for every page.
        Assert.Equal(60, reads.Value);
    }

    [Fact]
    public async Task A_row_a_later_cursor_page_repeats_stays_where_it_first_appeared()
    {
        var schema = DataListSchema.For<Ticket>(s => s.RowKey(t => t.Id));
        var pages = new Queue<DataListResult<Ticket>>(
        [
            new([new(1, "a", null), new(2, "b", null)], null, "1"),
            new([new(2, "b again", null), new(3, "c", null)], null, "2"),
            new([new(3, "c again", null), new(4, "d", null)], null, null),
        ]);
        using var controller = new DataListController<Ticket>(schema, (_, _) => ValueTask.FromResult(pages.Dequeue())) { PagingMode = DataListPagingMode.Cursor };

        await controller.LoadAsync(DataListState.Initial with { PageSize = 2 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(new[] { "a", "b", "c", "d" }, controller.Rows.Select(t => t.Title));
    }

    // A source that says what comes before and after each page: page n (from 0) has rows before it from page 1 on, and rows after it up to the third page.
    private static DataListController<Ticket> Bounded()
    {
        var schema = DataListSchema.For<Ticket>(s => s.RowKey(t => t.Id));
        DataListProvider<Ticket> provider = (request, _) =>
        {
            var paging = (DataListPaging.Cursor)request.Paging;
            var start = paging.After is { } after ? int.Parse(after, CultureInfo.InvariantCulture) : 0;
            var rows = Enumerable.Range(start + 1, 2).Select(i => new Ticket(i, $"T{i}", null)).ToList();
            var next = start < 4 ? (start + 2).ToString(CultureInfo.InvariantCulture) : null;
            return ValueTask.FromResult(new DataListResult<Ticket>(rows, null, next) { PreviousCursor = $"before-{start}", HasNextPage = next is not null });
        };
        return new DataListController<Ticket>(schema, provider) { PagingMode = DataListPagingMode.Cursor };
    }

    [Fact]
    public async Task An_appended_page_keeps_what_comes_before_the_first_page_and_takes_what_comes_after_it()
    {
        using var controller = Bounded();
        await controller.LoadAsync(DataListState.Initial with { PageSize = 2 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);

        var result = controller.Result!;
        Assert.Equal(4, result.Items.Count);
        Assert.Equal("before-0", result.PreviousCursor);
        Assert.True(result.HasPreviousPage);
        Assert.Equal("4", result.NextCursor);
        Assert.True(result.HasNextPage);

        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Null(controller.Result!.NextCursor);
        Assert.False(controller.Result.HasNextPage);
        Assert.Equal("before-0", controller.Result.PreviousCursor);
    }

    [Fact]
    public async Task A_refresh_of_several_pages_keeps_the_cursors_of_its_ends()
    {
        using var controller = Bounded();
        await controller.LoadAsync(DataListState.Initial with { PageSize = 2 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        await controller.RefreshAsync(Xunit.TestContext.Current.CancellationToken);

        var result = controller.Result!;
        Assert.Equal(4, result.Items.Count);
        Assert.Equal("before-0", result.PreviousCursor);
        Assert.Equal("4", result.NextCursor);
        Assert.True(result.HasNextPage);
    }

    private static (DataListController<Ticket> Controller, Ticket[] All) Hundred()
    {
        var schema = DataListSchema.For<Ticket>(s => s.RowKey(t => t.Id));
        Ticket[] all = [.. Enumerable.Range(1, 100).Select(i => new Ticket(i, $"T{i}", null))];
        DataListProvider<Ticket> provider = (request, _) =>
        {
            var paging = (DataListPaging.Cursor)request.Paging;
            var start = paging.After is { } after ? int.Parse(after, CultureInfo.InvariantCulture) : 0;
            var page = all.Skip(start).Take(paging.Take).ToList();
            var next = start + page.Count < all.Length ? (start + page.Count).ToString(CultureInfo.InvariantCulture) : null;
            return ValueTask.FromResult(new DataListResult<Ticket>(page, all.Length, next));
        };
        return (new DataListController<Ticket>(schema, provider) { PagingMode = DataListPagingMode.Cursor }, all);
    }

    [Fact]
    public async Task The_rows_of_an_earlier_result_stay_what_they_were_after_more_pages_are_appended()
    {
        var (controller, all) = Hundred();
        using var _ = controller;
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        var earlier = controller.Result!;
        var rows = controller.Rows;

        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);

        // The pages share their rows (nothing is copied per page), but a result keeps the rows it had: a snapshot, as before.
        Assert.Equal(20, rows.Count);
        Assert.Equal(all.Take(20), rows);
        Assert.Equal(all[19], rows[19]);
        Assert.Throws<ArgumentOutOfRangeException>(() => rows[20]);
        Assert.Equal(20, earlier.Items.Count);
        Assert.Equal(40, controller.Rows.Count);
        Assert.Equal(all.Take(40), controller.Rows);
        Assert.NotEqual(earlier, controller.Result);
        Assert.Equal(earlier, earlier with { Items = [.. all.Take(20)] });
    }

    [Fact]
    public async Task Pages_appended_after_an_update_of_the_rows_start_from_the_updated_rows()
    {
        var (controller, all) = Hundred();
        using var _ = controller;
        await controller.LoadAsync(DataListState.Initial with { PageSize = 10 }, cancellationToken: Xunit.TestContext.Current.CancellationToken);
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(1, controller.UpdateRows([new Ticket(5, "five", "me")]));
        await controller.LoadMoreAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(30, controller.Rows.Count);
        Assert.Equal("five", controller.Rows[4].Title);
        Assert.Equal(all.Skip(20).Take(10), controller.Rows.Skip(20));
    }

    [Fact]
    public void Appending_to_rows_that_are_not_the_last_of_their_store_copies_them_first()
    {
        var first = CursorRows<int>.Append([1, 2], 2, store => store.AddRange([3, 4]));
        var second = CursorRows<int>.Append(first, 1, store => store.Add(5));
        // first is no longer the last result of the store: appending to it again forks, so second keeps its rows.
        var fork = CursorRows<int>.Append(first, 1, store => store.Add(9));

        Assert.Equal([1, 2, 3, 4], first);
        Assert.Equal([1, 2, 3, 4, 5], second);
        Assert.Equal([1, 2, 3, 4, 9], fork);
        Assert.Equal(9, fork[4]);
        Assert.Equal(5, second[4]);
    }

    private static int CountRead(StrongBox<int> reads, int id)
    {
        reads.Value++;
        return id;
    }
}
