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

        await controller.LoadAsync(DataListState.Initial with { PageSize = 10 });
        for (var i = 0; i < 5; i++) await controller.LoadMoreAsync();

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

        await controller.LoadAsync(DataListState.Initial with { PageSize = 2 });
        await controller.LoadMoreAsync();
        await controller.LoadMoreAsync();

        Assert.Equal(new[] { "a", "b", "c", "d" }, controller.Rows.Select(t => t.Title));
    }

    private static int CountRead(StrongBox<int> reads, int id)
    {
        reads.Value++;
        return id;
    }
}
