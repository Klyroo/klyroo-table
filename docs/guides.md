# Guides

Each guide solves one task and assumes you finished [Getting started](getting-started.md): the services are registered, the imports are in `_Imports.razor` and the stylesheet is set up. The samples use a small `Order` model; the guides that need more say so.

- [Load rows from your own API](#load-rows-from-your-own-api)
- [Query a database with EF Core](#query-a-database-with-ef-core)
- [Refresh a list when its data changes](#refresh-a-list-when-its-data-changes)
- [Pick a kind of column](#pick-a-kind-of-column)
- [Filter rows and show counts](#filter-rows-and-show-counts), including a [filter row under the header](#filter-from-a-row-under-the-header)
- [Keep the state in the URL, or set it from code](#keep-the-state-in-the-url-or-set-it-from-code), including [remembered filters](#remember-a-filter-between-visits)
- [Select rows and run actions](#select-rows-and-run-actions)
- [Edit a row in a drawer or a modal](#edit-a-row-in-a-drawer-or-a-modal)
- [Edit cells in the table](#edit-cells-in-the-table)
- [Open, style and annotate rows](#open-style-and-annotate-rows)
- [Show what is loading and what is missing](#show-what-is-loading-and-what-is-missing)
- [Sort by several columns](#sort-by-several-columns)
- [Show a detail row under a row](#show-a-detail-row-under-a-row)
- [Export rows as CSV or Excel](#export-rows-as-csv-or-excel)
- [Group rows, total columns and show a tree](#group-rows-total-columns-and-show-a-tree)
- [Page by cursor and virtualize a long table](#page-by-cursor-and-virtualize-a-long-table)
- [Let users choose their columns](#let-users-choose-their-columns)
- [Write a part of your own](#write-a-part-of-your-own)
- [Group columns under a shared header](#group-columns-under-a-shared-header)
- [Change the texts, the look and the delays](#change-the-texts-the-look-and-the-delays)
- [Test your lists](#test-your-lists)

## Load rows from your own API

Goal: a list whose rows come from an HTTP endpoint, with search, sort and paging done on the server.

Give the list a `Provider` instead of `Items`. The list calls it with a `DataListRequest` (the page, sort, filters and search of the current state) and expects a `DataListResult<T>` back.

Start with what the client and the server share: the row type, its schema, and, for the client, a `JsonSerializerContext` that lists `DataListResult<Order>` so that reading the result needs no reflection. Put them in a library project that both reference, so the two sides cannot drift apart: the client needs the schema to know which fields sort and filter, and the server needs it to sanitize requests.

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;
using Klyroo.Query;

public sealed record Order(int Id, string Customer, string Country, decimal Total);

public static class OrderSchema
{
    public static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Search(o => o.Customer, o => o.Country)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Country, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable()));
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(DataListResult<Order>))]
public sealed partial class OrderJson : JsonSerializerContext;
```

On the client, post the request and read the result:

```razor
@page "/orders/api"
@inject HttpClient Http

<KlyDataList TItem="Order" Schema="OrderSchema.Schema" Provider="LoadAsync" Label="Orders" />

@code {
    private async ValueTask<DataListResult<Order>> LoadAsync(DataListRequest request, CancellationToken cancellationToken)
    {
        using var response = await Http.PostAsJsonAsync("api/orders/query", request, DataListJsonContext.Default.DataListRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync(OrderJson.Default.DataListResultOrder, cancellationToken);
        return result ?? new DataListResult<Order>([], 0, null, null);
    }
}
```

On the server, a minimal API endpoint runs the request against its data with the same schema. The schema drops what a request must not ask for (unknown fields, operators a filter does not allow, page sizes past the maximum) before it runs it:

```csharp
// Program.cs
using Klyroo.Query;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

Order[] orders = [new(1, "Acme", "France", 1200m), new(2, "Globex", "Germany", 800m)];

app.MapPost("/api/orders/query", (DataListRequest request) => OrderSchema.Schema.ExecuteInMemory(orders, request));

app.Run();
```

The token you receive is cancelled when a newer request replaces the one in flight (the user typed another letter), so pass it to the `HttpClient` and the stale request stops. `ExecuteInMemory` is the in-memory executor of Klyroo.Query; replace it with `schema.Apply(query, request)` over an `IQueryable` when the endpoint reads a database.

## Query a database with EF Core

Goal: a list over a `DbSet`, with the counting and loading done asynchronously by EF Core.

Give the list a `Queryable`. It turns each request into queries with the schema and runs them through the `IAsyncQueryExecutor` in the service container. The default one, `SynchronousDataListQueryExecutor`, calls `Count()` and `ToList()` and blocks the calling thread while the database answers: in Blazor Server that is the thread of the circuit. For a real database, add the package `Klyroo.Query.EntityFrameworkCore` and register its executor, which awaits EF Core and passes the cancellation token on:

```bash
dotnet add package Klyroo.Query.EntityFrameworkCore --prerelease
```

The entity and the context are ordinary EF Core code:

```csharp
using Microsoft.EntityFrameworkCore;

public sealed class Order
{
    public int Id { get; set; }
    public string Customer { get; set; } = "";
    public string Country { get; set; } = "";
    public decimal Total { get; set; }
}

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
```

Register the executor next to `AddKlyrooTable()`. `AddKlyrooTable()` registers the synchronous executor only when none is registered, so the order of the two calls does not matter:

```csharp
// Program.cs
using Klyroo.Query;
using Klyroo.Query.EntityFrameworkCore;
using Klyroo.Table;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKlyrooTable();
builder.Services.AddSingleton<IAsyncQueryExecutor>(EfAsyncQueryExecutor.Instance);
builder.Services.AddDbContextFactory<ShopContext>(o => o.UseSqlite("Data Source=shop.db"));
```

In the page, create a context for the list and keep the query in a field. A `DbContext` runs one query at a time, so a list needs a context of its own (a page with several lists needs one per list), and the list loads again whenever the `Queryable` reference changes, so an expression like `Db.Orders.AsNoTracking()` in the markup would reload the list on every render of the page:

```razor
@page "/orders/db"
@using Microsoft.EntityFrameworkCore
@implements IAsyncDisposable
@inject IDbContextFactory<ShopContext> Factory

<KlyDataList TItem="Order" Schema="Schema" Queryable="_orders" Label="Orders" />

@code {
    private ShopContext? _db;
    private IQueryable<Order> _orders = default!;

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Search(o => o.Customer, o => o.Country)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Country, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable())
        .DefaultSort(o => o.Id));

    protected override void OnInitialized()
    {
        _db = Factory.CreateDbContext();
        _orders = _db.Orders.AsNoTracking();
    }

    public async ValueTask DisposeAsync()
    {
        if (_db is not null) await _db.DisposeAsync();
    }
}
```

Building the query in `OnInitialized` means it exists before the list first renders. The list rejects an `AsQueryable()` over an in-memory collection, because its expressions would throw on a null along a path where a database returns null: use `Items` for rows that are already in memory. Text filters follow the collation of the database column, while the in-memory executor ignores case and accents.

## Refresh a list when its data changes

Goal: a list that loads again by itself when something else in the app adds, edits or removes a row.

Put the rows behind an `IDataListSource<TItem>`. It holds the schema, loads a page, and raises `Changed`. `DataListSource<TItem>` implements it from a schema and a provider; derive from it, or make one where you register your services:

```csharp
using Klyroo.Query;
using Klyroo.Table;

public sealed class OrderSource(OrderStore store)
    : DataListSource<Order>(OrderSchema.Schema, (request, ct) => store.LoadAsync(request, ct))
{
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await store.AddAsync(order, cancellationToken);
        NotifyChanged();
    }
}
```

Give it to the list. There is no `Schema` to pass and no `RefreshAsync` to call:

```razor
@inject OrderSource Orders

<KlyDataList TItem="Order" Source="Orders" Label="Orders" />
<KlyButton OnClick="@(() => Orders.AddAsync(new Order(0, "Acme", "France", 120)))">Add an order</KlyButton>
```

The list keeps its page, search, filters and selection, and the previous rows stay on screen during the load. Changes that arrive while a load runs lead to one more load, not one each. `NotifyChanged` can be called from any thread, so a SignalR handler or a background service can call it. The list stops listening when it leaves the page.

Two shortcuts cover the sources you already have:

- `DataListSource.FromItems(schema, items)` runs the requests over rows in memory. A list is read again at each load: change it, then call `NotifyChanged()`.
- `DataListSource.FromQueryable(schema, factory.CreateDbContext, db => db.Orders, EfAsyncQueryExecutor.Instance)` creates a context for each load and disposes it after, with the `IDbContextFactory<T>` of EF Core. Without the factory, `FromQueryable(schema, () => db.Orders, executor)` asks for the query of a context of yours, which nothing disposes.

Leave `Schema` out of a list with a `Source`: the list takes the one of its source, and another instance is an error. A list does not dispose its source; the container or the page that made it does.

A source registered as a singleton is shared by every user of a server app. Register it as scoped when its rows depend on who is signed in.

## Pick a kind of column

Goal: show typed values, schema fields and templates in one table without writing a type argument.

A column comes in three kinds, and the list supplies the row type, so none of them takes a `TItem`:

```razor
<KlyDataList Items="Orders" Schema="Schema" Label="Orders">
    <KlyDataListTable>
        <KlyDataListColumn Property="@(o => o.Total)" Format="C0" Align="DataListAlign.End"
                           Summary="DataListSummaryKind.Sum" />
        <KlyDataListColumn Property="@(o => o.Placed)" Format="d"
                           SummaryValue="@(rows => rows.Max(r => r.Placed))" SummaryFormat="d" />
        <KlyDataListFieldColumn Field="country" Title="Country" />
        <KlyDataListTemplateColumn Title="Status" Key="paid">
            <Template Context="order"><KlyBadge Label="@(order.Paid ? "Paid" : "Open")" /></Template>
        </KlyDataListTemplateColumn>
    </KlyDataListTable>
</KlyDataList>
```

- `KlyDataListColumn` takes a `Property` expression and infers the value type from it. The cell shows the value formatted with `Format`, `SummaryValue` returns the same type, and with no schema on the list these columns describe it (their key is the member path in camel case, and they sort unless you give `Sortable="false"`).
- `KlyDataListColumn` also takes a `Value`, a plain function, in place of `Property` (see [Read a value with a function](#read-a-value-with-a-function)).
- `KlyDataListFieldColumn` names a field of the schema by `Field`. It needs a schema and reads the text of the field through the schema, so the sort, the filter and the cell agree.
- `KlyDataListTemplateColumn` renders a `Template`. Give it a `Key` that names a schema field and its header sorts by that field, and a CSV export and a summary read the field as well.

All three share the parameters for the title, alignment, widths, pinning, visibility, the header menu, summaries and the CSS class. A custom `SummaryValue` that returns a number stays a number for the footer to format; any other type is shown as text with `SummaryFormat` or `Format`. A `Sum` or `Average` over text or dates is 0 or empty, because only numeric values add up. A `Count` is a number of rows and ignores the column `Format`; give `SummaryFormat` to format it.

### Read a value with a function

Goal: a column whose value is computed, or a page published ahead of time where expressions are better avoided.

`Property` is an expression: it names the column, and a path longer than one property is compiled the first time a page shows it. `Value` is a function that the column calls as it is. A function has no name, so give the column a `Key` when it should sort, and a `SetValue` when it should be edited:

```razor
<KlyDataList Items="Lines" UrlSync="false" Label="Lines">
    <KlyDataListTable EditMode="DataListEditMode.Cell">
        <KlyDataListColumn Property="@(l => l.Product)" Title="Product" />
        <KlyDataListColumn Key="total" Value="@(l => l.Quantity * l.Price)" Title="Total" Format="C2"
                           Align="DataListAlign.End" Summary="DataListSummaryKind.Sum" />
        <KlyDataListColumn Key="price" Value="@(l => l.Price)" SetValue="@((l, price) => l.Price = Math.Round(price, 2))"
                           Title="Price" Format="C2" Editable="true" />
    </KlyDataListTable>
</KlyDataList>

@code {
    private sealed class Line
    {
        public string Product { get; init; } = "";
        public int Quantity { get; init; }
        public decimal Price { get; set; }
    }

    private readonly List<Line> Lines =
    [
        new() { Product = "Lamp", Quantity = 2, Price = 45m },
        new() { Product = "Desk", Quantity = 1, Price = 320m },
    ];
}
```

- A column takes a `Property` or a `Value`, not both, and throws when it has neither.
- Without a schema on the list, a `Value` column with a `Key` describes a sortable field, like a `Property` column. With a schema, the `Key` names one of its fields, and the header sorts by that field, not by the function.
- `SetValue` also works beside a `Property`: it replaces the setter of the property, to round a number or to write a member that has no public setter.

## Filter rows and show counts

Goal: filters on several kinds of fields, with the number of rows behind each option.

Filters are declared on the schema fields. Five kinds exist: `DataListFilter.Text()`, `Option()`, `Boolean()`, `Number()` and `Date()`. `WithFacets()` on an option or boolean filter makes the list ask for the row count of each option and show it next to the option. A text filter offers "contains", "is" and "is not"; `DataListFilter.Text().WithOperators(FilterOperator.Contains, FilterOperator.StartsWith, FilterOperator.EndsWith)` adds "starts with" and "ends with", named in every message table.

```razor
@page "/orders/filters"

<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders">
    <div class="grid gap-4 md:grid-cols-[16rem_1fr]">
        <KlyDataListFilterPanel TItem="Order" Description="Narrow the orders" />
        <div class="flex flex-col gap-3">
            <KlyDataListSearch TItem="Order" />
            <KlyDataListFilterTags TItem="Order" ShowClear="true" />
            <KlyDataListTable TItem="Order">
                <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
                <KlyDataListFieldColumn TItem="Order" Field="country" Title="Country" />
                <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
                <KlyDataListFieldColumn TItem="Order" Field="placed" Title="Placed" Format="d" />
            </KlyDataListTable>
            <KlyDataListPagination TItem="Order" />
        </div>
    </div>
</KlyDataList>

@code {
    private sealed record Order(int Id, string Customer, string Country, decimal Total, bool Paid, DateOnly Placed);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Search(o => o.Customer)
        .Field(o => o.Customer, f => f.Sortable().Filter(DataListFilter.Text()))
        .Field(o => o.Country, f => f.Sortable().Filter(DataListFilter.Option().WithFacets().WithOptionLimit(8)))
        .Field(o => o.Total, f => f.Sortable().Filter(DataListFilter.Number(min: 0)))
        .Field(o => o.Paid, f => f.Filter(DataListFilter.Boolean().WithFacets()))
        .Field(o => o.Placed, f => f.Sortable().Filter(DataListFilter.Date()))
        .DefaultSort(o => o.Placed, descending: true));

    private static readonly Order[] Orders =
    [
        new(1, "Acme", "France", 1200m, true, new DateOnly(2026, 11, 2)),
        new(2, "Globex", "Germany", 800m, false, new DateOnly(2026, 11, 9)),
        new(3, "Initech", "France", 450m, true, new DateOnly(2026, 11, 20)),
    ];
}
```

The filter tags show one tag per active filter and open its editor in a popover. The filter panel shows every filter of the schema as a section with the same editors, which suits a sidebar or a slideover on a small screen. A count leaves out the rule of its own filter, so ticking France does not hide the other countries, while every other filter and the search narrow the numbers. A filter with a very long or private list of options loads them page by page with `DataListFilter.WithRemoteOptions`, described in [Load the options of a filter from a service](https://query.klyroo.xyz/guides/#load-the-options-of-a-filter-from-a-service) of Klyroo.Query.

Both parts apply a change at once by default. Set `ApplyMode="DataListApplyMode.Submit"` to keep the changes until the user presses Apply. Statically rendered, the panel is one GET form whose Apply button sends every field.

### Filter from a row under the header

Goal: a field under each column header, as in a spreadsheet, that filters while the user types.

Set `FilterRow="true"` on the table. Each column whose key names a filter of the schema gets a field bound to that filter, so the row, the filter tags, the panel and the URL always agree.

```razor
<KlyDataListTable TItem="Order" FilterRow="true">
    <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
    <KlyDataListFieldColumn TItem="Order" Field="country" Title="Country" />
    <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
    <KlyDataListFieldColumn TItem="Order" Field="paid" Title="Paid" FilterRow="false" />
    <KlyDataListFieldColumn TItem="Order" Field="placed" Title="Placed" Format="d" />
</KlyDataListTable>
```

- **One field per kind of filter.** A text filter "contains" what is typed (after the pause of `KlyrooTableOptions.SearchDebounce`, Enter or leaving the field; Escape empties it), a number or a date filter "is" the value, a yes/no filter and an option filter pick one value or Any from a select.
- **Named and clearable.** Each field is named "Value for {column}", and a button named "Remove filter {column}" takes its filter off. A rule the row cannot show as is (a range set in the popover, several options) appears as the placeholder of its field, and the button still removes it.
- **Server data.** A change sets the filter rule of the list, so a `Provider` or a `Queryable` receives it in its request like any other filter. A typed value replaces the URL instead of adding a history entry, and the list goes back to its first page.
- **Columns choose.** `FilterRow="false"` on a column leaves its cell empty, and `FilterTemplate` draws a field of your own: its context has the `Rule` of the filter and `Apply(rule)` to change it.

The row is interactive only (a static render has the filter tags and the panel), and `DataListUi.FilterRow` styles it (`Ui="@(new DataListUi { FilterRow = new() { Cell = "py-1" } })"`).

### Place the filter parts yourself

The tags and the panel are made of smaller parts, which also work on their own anywhere inside the list: a button that adds a filter, a button that clears them all, and the editor of one filter.

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders">
    <div class="flex items-center gap-2">
        <KlyDataListAddFilter TItem="Order" SearchThreshold="5" />
        <KlyDataListClearFilters TItem="Order" Label="Show every order" />
    </div>
    <div class="max-w-xs">
        <KlyDataListFilterEditor TItem="Order" Key="country" />
    </div>
    <KlyDataListTable TItem="Order">...</KlyDataListTable>
</KlyDataList>
```

`KlyDataListAddFilter` lists the filters that are not on yet and opens the editor of the one the user picks; from `SearchThreshold` filters (8 by default) its menu has a search field. `KlyDataListClearFilters` shows only while a filter is on, and leaves the search and the sort alone. `KlyDataListFilterEditor` takes the `Key` of a filter of the schema and draws the editor of its kind.

## Keep the state in the URL, or set it from code

Goal: several lists on one page that keep their own state, and a button that changes a list from outside.

By default a list writes its state to the query string: `q` (search), `p` (page), `ps` (page size), `s` (sort, `name|-total` with a leading `-` for descending), `f.<key>` (filters), `c` (cursor), `cb` (the cursor a page ends before, with `BackwardPaging` only) and `l` (layout). Values equal to the defaults of the schema are left out. A page with more than one list needs a distinct `UrlKey` on each, which prefixes the keys (`late.p`, `paid.p`); two lists that claim the same keys on one page throw an `InvalidOperationException`.

Bind `State` to read or set the state from your code. A value you set is written to the URL as a history entry, or loaded directly when `UrlSync` is off:

```razor
@page "/orders/state"

<div class="flex gap-2">
    <KlyButton Label="Biggest first" OnClick="BiggestFirst" />
    <KlyButton Label="Reset" Variant="KlyButtonVariant.Outline" OnClick="Reset" />
</div>

<KlyDataList TItem="Order" Schema="Schema" Items="Orders" @bind-State="_state" UrlKey="late" Label="Late orders" />
<KlyDataList TItem="Order" Schema="Schema" Items="Orders" UrlKey="paid" Label="Paid orders" />

<p>Page @_state?.Page, sorted by @(_state?.Sort.FirstOrDefault()?.Key ?? "default")</p>

@code {
    private sealed record Order(int Id, string Customer, decimal Total);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable()));

    private static readonly Order[] Orders = [new(1, "Acme", 1200m), new(2, "Globex", 800m)];

    private DataListState? _state;

    private void BiggestFirst() => _state = DataListState.Initial with { Sort = [new DataListSort("total", Descending: true)] };

    private void Reset() => _state = null;
}
```

With URL sync on, the URL wins at the start: the value you bind only starts the list when the address holds none of its keys. Turn `UrlSync` off for a list in a dialog or a drawer, where the address should not change. To reset from inside the list, `KlyDataList<TItem>.ResetAll()` takes search and filters back to the schema defaults, clears the selection and the tree expansion.

### Remember a filter between visits

Mark a filter with `WithPersist()` and the list keeps its last value in the browser, so a user who always looks at one region finds it selected on the next visit:

```csharp
.Field(o => o.Country, f => f.Filter(DataListFilter.Option().WithFacets().WithPersist()))
```

Each change of such a filter is written to `localStorage` under `klyroo-dl-filter:<full name of the row type>:<PersistKey or UrlKey>:<filter key>`, as the URL keys of its rules (`f.country=France%2CSpain`), and clearing the filter or setting it back to its schema default removes the entry. On its first interactive render, and again whenever a navigation brings the page back to an address that says nothing about such a filter (a menu link to the page, Back), the list reads the entries of the filters the address does not name (with URL sync off, of those the bound `State` leaves at their default), applies them on page 1 and writes them to the address without a history entry. Clearing a filter in the list itself is not such a navigation: the filter stays cleared and its entry is removed. A filter the address does name keeps the address value, and that value is not stored until the user changes it. A stored value is read like an address, so one the schema no longer accepts is dropped.

Storage exists only in the browser: a static render and a prerender neither read nor write it, so a prerendered page first shows the list without the remembered value and the interactive render then loads it with the value. Give lists of the same row type on different pages a `UrlKey` or a `PersistKey` when their filters should not share a value. When the browser refuses storage (private browsing, blocked site data, a full quota) the filter behaves as if it were not marked.

## Select rows and run actions

Goal: a checkbox column, bulk actions on the ticked rows (or on every result), and actions on each row.

Selection needs a `RowKey` in the schema and an interactive render. A `KlyDataListSelectionActions` bar turns it on by itself. `DataListAction<T>` describes a bulk action; `DataListRowAction<T>` describes a row action. An action that throws, or a row action that calls `Fail`, marks the run as failed: the selection stays, the list is not refreshed, `OnError` or `OnRowActionError` is raised and nothing reaches the page.

```razor
@page "/orders/actions"
@rendermode InteractiveServer

<KlyDataList TItem="Order" Schema="Schema" Provider="LoadAsync" Label="Orders">
    <KlyDataListSelectionActions TItem="Order" Actions="_bulk" OnError="OnBulkError" />
    <KlyDataListTable TItem="Order" RowActions="_rowActions" OnRowActionError="OnRowError">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
    </KlyDataListTable>
    <KlyDataListPagination TItem="Order" />
</KlyDataList>

<p>@_message</p>

@code {
    private sealed record Order(int Id, string Customer, decimal Total);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable()));

    private List<Order> _orders = [new(1, "Acme", 1200m), new(2, "Globex", 800m), new(3, "Initech", 450m)];
    private string _message = "";
    private IReadOnlyList<DataListAction<Order>> _bulk = [];
    private IReadOnlyList<DataListRowAction<Order>> _rowActions = [];

    private ValueTask<DataListResult<Order>> LoadAsync(DataListRequest request, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Schema.ExecuteInMemory(_orders, request));

    protected override void OnInitialized()
    {
        _bulk =
        [
            new DataListAction<Order>
            {
                Key = "delete",
                Label = "Delete",
                Icon = "trash",
                Color = KlyColor.Error,
                Confirm = new DataListActionConfirm<Order>
                {
                    Title = "Delete orders",
                    Description = c => $"{c.TargetCount} orders will be deleted.",
                    ConfirmLabel = "Delete",
                },
                ClearSelection = DataListSelectionClear.Success,
                RefreshOnSuccess = true,
                OnExecute = c =>
                {
                    var keys = c.SelectedKeys.ToHashSet();
                    _orders = _orders.Where(o => !keys.Contains(o.Id.ToString())).ToList();
                    return Task.CompletedTask;
                },
            },
        ];
        _rowActions =
        [
            new DataListRowAction<Order>
            {
                Key = "show",
                Label = "Show",
                Href = c => $"/orders/{c.Item.Id}",
            },
            new DataListRowAction<Order>
            {
                Key = "refund",
                Label = "Refund",
                Icon = "copy",
                Visible = c => c.Item.Total > 500m,
                OnExecute = c =>
                {
                    c.Fail("The payment provider is not reachable.");
                    return Task.CompletedTask;
                },
            },
        ];
    }

    private void OnBulkError(DataListActionFailure<Order> failure) => _message = $"{failure.Action.Label} failed: {failure.Exception.Message}";

    private void OnRowError(DataListRowActionFailure<Order> failure) => _message = failure.Message ?? failure.Exception?.Message ?? "";
}
```

Three details are easy to miss. The list here reads its rows through a provider, so `RefreshOnSuccess` loads them again after the delete and the removed orders disappear. `c.TargetCount` is the number to show in a confirmation, because it is right for ticked rows and for every result, while `SelectedItems.Count` is not before the action runs. And when the source knows the total (`DataListResult.TotalCount`), the bar offers "Select all N results": the action then receives `Scope = DataListActionScope.All` and a `Request` that describes the whole query (search, filters, sort, no paging). A list over a provider or a queryable never holds those rows, so send that request to your server and apply it there with `schema.Apply(query, request)`.

A list over a provider or a queryable unticks the rows that leave the page. Set `SelectionScope` to keep them, for example to pick orders on several pages and handle them together:

```razor
<KlyDataList TItem="Order" Schema="Schema" Provider="LoadAsync" Label="Orders"
             SelectionScope="DataListSelectionScope.AcrossPages" @bind-SelectedKeys="_picked">
    <KlyDataListSelectionActions TItem="Order" Actions="_bulk" />
    <KlyDataListTable TItem="Order" />
    <KlyDataListPagination TItem="Order" />
</KlyDataList>

@code {
    private IReadOnlySet<string> _picked = new HashSet<string>();
}
```

The ticked rows then stay through pages, sorts and refreshes of the same search and filters. Another search or filter keeps only the ticked rows among the first rows it returns, because the list cannot know which of the others still match. The list keeps each row as it was when it was last on screen, and it does not learn that a row was deleted on the server while its page was not shown: such a row stays ticked, so check the keys on your server. An action that deletes the ticked rows clears the selection itself (`ClearSelection`, as above). Keys you give in `SelectedKeys` for rows that are not loaded yet count as ticked, but their rows are not in `SelectedItems` before their page is shown.

The two callbacks receive different contexts. A bulk action gets a `DataListActionContext<T>`: the ticked keys and rows, the scope and the request. A row action gets a `DataListRowActionContext<T>`: the row (`Item`), its key and place, and `Fail`, which reports a failure without throwing.

The table places the row actions for you. In a template of your own, a card for example, place `KlyDataListRowActions` with the same actions:

```razor
<KlyDataListGrid TItem="Order">
    <ItemTemplate Context="order">
        <strong>@order.Customer</strong>
        <KlyDataListRowActions Item="order" Actions="_rowActions" MaxVisible="1" />
    </ItemTemplate>
</KlyDataListGrid>
```

A row action with a `Href` is a link and works in a statically rendered list; every other action needs interactivity. Each row action button group shows up to `RowActionsMaxVisible` buttons (3), puts the rest in a menu, and below the `md` breakpoint collapses into one button that opens a sheet.

## Edit a row in a drawer or a modal

Goal: let users change a row in a form, with the table staying read-only.

A form suits a row with many fields, fields that are not columns, or values that need room (a long text, a file). The table shows rows and reports what the user asks for: editing is a row action that opens a form, waits for the answer, saves it where your data lives, and tells the list what changed. For a few short values, [edit the cells in the table](#edit-cells-in-the-table) instead. Two ways to ask for the values:

**A Klyroo.Form drawer.** `FormService.CreateFormAsync` opens a `FormSchema` in a drawer (or a modal, or fullscreen) and returns a task, so the row action reads like a function. It needs `<KlyFormProvider>` in the layout and `AddKlyrooForm()` next to `AddKlyrooTable()`.

```razor
@page "/employees"
@rendermode InteractiveServer
@inject FormService Forms
@inject EmployeeStore Store

<KlyDataList TItem="Employee" Schema="Schema" Provider="LoadAsync" Label="Employees">
    <KlyDataListTable TItem="Employee" RowActions="_rowActions">
        <KlyDataListFieldColumn TItem="Employee" Field="name" Title="Name" />
        <KlyDataListFieldColumn TItem="Employee" Field="email" Title="Email" />
    </KlyDataListTable>
    <KlyDataListPagination TItem="Employee" />
</KlyDataList>

@code {
    private sealed record Employee(int Id, string Name, string Email, int Version);

    private static readonly DataListSchema<Employee> Schema = DataListSchema.For<Employee>(s => s
        .RowKey(e => e.Id)
        .RowLabel(e => e.Name)
        .Field(e => e.Name, f => f.Key("name").Sortable())
        .Field(e => e.Email, f => f.Key("email")));

    private static readonly FormSchema EditSchema = new()
    {
        FormKey = "edit-employee",
        Title = "Edit employee",
        Fields =
        [
            new FormFieldSchema { Key = "name", Label = "Name", Required = true },
            new FormFieldSchema { Key = "email", Label = "Email", Required = true },
        ],
    };

    private IReadOnlyList<DataListRowAction<Employee>> _rowActions = [];

    private ValueTask<DataListResult<Employee>> LoadAsync(DataListRequest request, CancellationToken ct) =>
        Store.QueryAsync(request, ct);

    protected override void OnInitialized() =>
        _rowActions =
        [
            new DataListRowAction<Employee>
            {
                Key = "edit",
                Label = "Edit",
                Icon = "pencil",
                OnExecute = async c =>
                {
                    var outcome = await Forms.CreateFormAsync(
                        EditSchema,
                        new Dictionary<string, object?> { ["name"] = c.Item.Name, ["email"] = c.Item.Email },
                        FormShellMode.Drawer);
                    if (!outcome.IsCompleted) return; // the user closed the drawer

                    var saved = await Store.SaveAsync(
                        c.Item with { Name = (string)outcome.FormData["name"]!, Email = (string)outcome.FormData["email"]! },
                        c.CancellationToken);
                    if (saved is null)
                    {
                        c.Fail("Someone else changed this employee. Reload and try again.");
                        return;
                    }
                    c.List.UpdateRow(saved);
                },
            },
        ];
}
```

While the drawer is open the action counts as running: its button shows a spinner and cannot start twice, and a thrown exception or `c.Fail` keeps the list as it is and raises `OnRowActionError` of the table.

**A Klyroo.UI modal.** For a form of your own, keep the open state and the edited copy in the page and bind a `KlyModal` to it. The row action only fills them in (`Employee`, `Schema`, `LoadAsync` and `Store` are the ones of the first page):

```razor
<KlyDataList TItem="Employee" Schema="Schema" Provider="LoadAsync" Label="Employees">
    <KlyDataListTable TItem="Employee" RowActions="_rowActions">
        <KlyDataListFieldColumn TItem="Employee" Field="name" Title="Name" />
    </KlyDataListTable>
    <KlyDataListPagination TItem="Employee" />
</KlyDataList>

<KlyModal @bind-Open="_open" Title="Edit employee">
    <Body>
        <KlyFormField Label="Name">
            <KlyInput @bind-Value="_name" />
        </KlyFormField>
    </Body>
    <Footer>
        <KlyButton Label="Cancel" Variant="KlyButtonVariant.Ghost" data-kly-close />
        <KlyButton Label="Save" OnClick="SaveAsync" />
    </Footer>
</KlyModal>

@code {
    private DataListContext<Employee>? _list;
    private Employee? _editing;
    private string? _name;
    private bool _open;

    private IReadOnlyList<DataListRowAction<Employee>> _rowActions => [
        new DataListRowAction<Employee>
        {
            Key = "edit",
            Label = "Edit",
            OnExecute = c =>
            {
                _list = c.List;
                _editing = c.Item;
                _name = c.Item.Name;
                _open = true;
                return Task.CompletedTask;
            },
        },
    ];

    private async Task SaveAsync()
    {
        if (_editing is null || _list is null || string.IsNullOrWhiteSpace(_name)) return;
        var saved = await Store.SaveAsync(_editing with { Name = _name.Trim() }, CancellationToken.None);
        if (saved is not null) _list.UpdateRow(saved);
        _open = false;
    }
}
```

In both, `DataListContext<T>.UpdateRow` replaces the row in the loaded result by its row key, without asking the source again, which is right after a save that returns the stored row. Use `await c.List.RefreshAsync()` (or `RefreshOnSuccess = true` on the action) instead when the change can move the row, for example when it is sorted or filtered by the field that was edited, or when other rows depend on it. The schema needs a `RowKey` for `UpdateRow` to find the row. Validation belongs in the form (`FormSchema` rules, or an `EditForm` with Klyroo.UI fields), and a server-side refusal belongs in `c.Fail(...)` so the table reports it.

## Edit cells in the table

Goal: change a value where it is shown, as in a spreadsheet.

Set `EditMode` on the table and `Editable="true"` on the typed columns (`KlyDataListColumn`) that can change. The value is written to the row when the `Property` of the column is a member with a setter, or with the `SetValue` of the column; `OnCellCommit` is where you save it.

```razor
@page "/orders/edit-cells"

<KlyDataList TItem="Order" Items="Orders" Label="Orders">
    <KlyDataListTable TItem="Order" EditMode="DataListEditMode.Cell" OnCellCommit="SaveAsync">
        <KlyDataListColumn Property="@(o => o.Customer)" Title="Customer" Editable="true"
                           ValidateEdit="@((o, name) => string.IsNullOrWhiteSpace(name) ? "A customer is required" : null)" />
        <KlyDataListColumn Property="@(o => o.Total)" Title="Total" Format="C0" Align="DataListAlign.End" Editable="true" />
        <KlyDataListColumn Property="@(o => o.Status)" Title="Status" Editable="true" CanEdit="@(o => o.Status != Status.Shipped)" />
        <KlyDataListColumn Property="@(o => o.Placed)" Title="Placed" Format="d" />
    </KlyDataListTable>
</KlyDataList>

@code {
    private enum Status { New, Paid, Shipped }

    private sealed class Order
    {
        public int Id { get; init; }
        public string Customer { get; set; } = "";
        public decimal Total { get; set; }
        public Status Status { get; set; }
        public DateOnly Placed { get; init; }
    }

    private readonly List<Order> Orders =
    [
        new() { Id = 1, Customer = "Acme", Total = 1200m, Status = Status.Paid, Placed = new(2026, 11, 2) },
        new() { Id = 2, Customer = "Globex", Total = 800m, Status = Status.New, Placed = new(2026, 11, 9) },
    ];

    private async Task SaveAsync(DataListCellCommitArgs<Order> change)
    {
        // Save change.Item with change.NewValue for change.ColumnKey. Refuse it with a message, or drop it:
        // change.Error = "The order is locked";   change.Cancel = true;
        await Task.CompletedTask;
    }
}
```

- **Keys.** The table becomes an ARIA grid (the keys of `KeyboardNavigation="Grid"`). On an editable cell Enter, F2 or a double click opens the editor and puts the focus in it. Enter commits and moves down, Tab and Shift+Tab commit and open the next or previous editable cell, Escape cancels, and moving the focus elsewhere on the page commits. The focus comes back to the cell when the editor closes.
- **Editors by type.** A string gets a text field, a number a field read in the culture of the page, a `bool` a check box, a `DateOnly` or a `DateTime` a date picker, an enum a select of its names. Any other type, or another look, takes an `EditTemplate`: its context has `Value`, `ValueChanged`, `Error`, `CommitAsync()`, `Cancel()` and `Attributes` (id, accessible name, invalid state) to spread on your field.
- **Checks.** `ValidateEdit` (synchronous) and `ValidateEditAsync` (a call to the server) return a message to refuse a value. A text a number field cannot read is refused with "Enter a valid value". `OnCellCommit` runs next and can refuse (`Error`) or drop (`Cancel`) the change. A refused value keeps the editor open, with the message under the field in a live region, tied to it by `aria-invalid` and `aria-describedby`.
- **Rows that cannot be written.** A record, or a member with `init`, is not written unless the column has a `SetValue`: `OnCellCommit` gets the new value and you replace the row, with `change.List.UpdateRow(change.Item with { ... })` for instance. `CanEdit` closes the cell of some rows, and cells that cannot be edited carry `aria-readonly="true"`.
- **A whole row at once.** `EditMode="DataListEditMode.Row"` opens every editable cell of the row, with Save and Cancel buttons after the last one. Enter commits the row, Escape cancels it, Tab moves between its fields, and `OnRowCommit` receives the old and new values (`ChangedKeys` lists what changed) before they are written.

Editing is interactive only: a static render shows the values. `DataListUi.Editing` (`Editor`, `Error`, `RowActions`) styles the editors.

## Open, style and annotate rows

Goal: make a row lead somewhere, react to a click on it, and style or tag rows and cells from the data.

```razor
<KlyDataListTable TItem="Order"
                  RowHref="@(o => $"/orders/{o.Id}")"
                  RowClass="@(o => o.Status == "Archived" ? "opacity-60" : null)"
                  RowAttributes="@(o => new Dictionary<string, object> { ["data-order"] = o.Id })">
    <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
    <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End"
                       CellClass="@(o => o.Total > 1000m ? "font-semibold text-(--klyroo-error-text)" : null)" />
</KlyDataListTable>
```

`RowHref` gives each row with an address an empty link named "Open {row label}" (the `RowLabel` of the schema, else "Open row 3"). The link is stretched over the whole row with CSS, so a click anywhere on the row opens the page, the link is the one Tab stop of the row and Enter follows it, and it is a real `<a>` in a static render. Links, buttons, boxes and fields inside the row (the selection box, the row actions, a link in a cell template) are lifted above it and keep their own clicks. The address is written as given, so check the scheme of anything a user typed. Pinned columns float above the link: a pinned column that sits after it does not take the click, and the link is put in the first column that is not pinned.

`OnRowClick` is for the interactive case. It runs for a click on the row that did not land on a link, button, box or field inside it (the padding of the selection, detail and actions cells counts as inside, and so does anything marked `data-row-ignore`; a click that ends a text selection is ignored too), and for Enter or Space while the row itself has the focus, so the row is reachable with Tab. The browser makes that decision before anything is sent, so a click on a checkbox or a key typed in a field costs no round trip. The argument carries the row, its key, its place on the page and the modifier keys:

```razor
<KlyDataListTable TItem="Order" OnRowClick="Open">...</KlyDataListTable>

@code {
    private void Open(DataListRowClickArgs<Order> click)
    {
        if (click.CtrlKey || click.MetaKey) _selected.Add(click.Item);
        else _current = click.Item;
    }
}
```

A row with an address is not activated through the browser events, because its link already does it; `OnRowClick` is then raised from the click on the link (with its modifier keys) and the navigation still happens. **`RowHref` is the accessible way to open a row**: the focusable row of `OnRowClick` has no role, so a screen reader announces its cells, not an action, and the click should stay a shortcut for the same thing. The price of the link is that the text of a row that has one cannot be selected with the mouse, because the link covers it. A control of your own inside a cell that is not a link, button or field can opt out of the row click with `data-row-ignore`. A static render has no row click; use `RowHref` there.

`RowClass` and `RowAttributes` receive the item and run on every render of the row, so keep them cheap; `class` and `data-slot` in `RowAttributes` are ignored in favor of `RowClass`. `CellClass` on a column styles that cell only (the header keeps `Class`).

## Show what is loading and what is missing

Goal: a first screen that looks like the table to come, and an empty list that says what to do next.

`Skeleton` on a column picks the shape drawn while the first rows load (`DataListSkeletonKind.Text` by default). `EmptyState` changes the message of a list that has no rows at all, with an optional action:

```razor
<KlyDataListTable TItem="Order" EmptyState="_empty">
    <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" Skeleton="DataListSkeletonKind.Avatar" />
    <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Skeleton="DataListSkeletonKind.Number" />
</KlyDataListTable>

@code {
    private static readonly DataListEmptyState _empty = new()
    {
        Icon = "inbox",
        Title = "No orders yet",
        Description = "Orders appear here as soon as a customer pays.",
        Action = new DataListEmptyAction { Label = "Create an order", Href = "/orders/new" },
    };
}
```

A `DataListEmptyAction` with an `Href` is a link, so it also works in a static render; one with an `OnClick` needs an interactive page. When a search or a filter matches nothing, the list shows its own message with a button to clear them instead, and never your action: the rows exist, they are only filtered out. `DataListEmptyUi` restyles the parts of `KlyDataListEmpty`, the component behind both messages.

## Sort by several columns

Goal: let users sort by a second and a third column, like a spreadsheet or a DataGrid.

The query layer already takes a list of sorts, and the state keeps it in the URL (`s=team|-salary`). In the table a plain click on a sortable header keeps one sort, as before: ascending, then descending, then the default sort; a column that is in the sort but not first becomes the only sort, ascending. **Shift+click** appends instead: a column that is not sorted yet joins the end of the list ascending, a second Shift+click turns it descending in place, and a third takes it out. The other sorts stay.

While more than one sort is active, each sorted header shows its place in the list (1, 2, 3) beside its arrow, and the accessible name of its button adds "sort order 2". `aria-sort` stays on the first sort only, which is the one assistive technology reads as the sort of the table. The sort buttons carry the tooltip "Shift+click to add to the sort" (`SortAppendHint`). A static render has plain links only: they keep one sort, because a link cannot see the Shift key.

`KlyDataListSortMenu` edits the same list. With `Multiple` left at its default (`null`) the menu keeps picking one field and its direction until the list sorts by two or more, then lists the active sorts in order with buttons to reverse, move earlier or later and remove each, and below them the fields that can still be added. `Multiple="true"` shows that editor from the start, `Multiple="false"` never does.

```razor
<KlyDataListSortMenu TItem="Order" Multiple="true" />
```

From code, `DataListContext<T>` has `NextSort(state, key, append)`, `AddSort`, `RemoveSort`, `ReverseSort` and `MoveSort`, each returning the new state on the first page, and `SortIndex(key)` and `SortDescending(key)` read any position of `EffectiveSort`.

## Show a detail row under a row

Goal: a master-detail table, where a button opens a full-width row of extra content under its row.

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="_orders">
    <KlyDataListTable TItem="Order">
        <DetailTemplate Context="order">
            <dl class="grid grid-cols-2 gap-2">
                <dt>Ship to</dt><dd>@order.Address</dd>
                <dt>Lines</dt><dd>@order.LineCount</dd>
            </dl>
        </DetailTemplate>
        <ChildContent>
            <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
            <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" />
        </ChildContent>
    </KlyDataListTable>
</KlyDataList>
```

`DetailTemplate` adds a first column with one button per row. The button has `aria-expanded`, is named "Show details for {row label}" (or "Hide details for ..."), and gets `aria-controls` pointing to the detail row while it is open; ArrowRight opens and ArrowLeft closes from the button, like the tree toggle. The detail is a `<tr>` with one cell that spans every column, drawn right after its row.

Which rows are open is the row expansion state of the list, the one a tree uses, so you can read and drive it from code with `DataListContext<T>`: `IsRowExpanded(key)`, `SetRowExpanded(key, true)`, `ExpandAll()`, `CollapseAll()` and `ExpandedKeys`. The key is the row key of the schema, so give the schema a `RowKey` if rows should stay open when the page reloads or the sort changes; without one (or when its keys repeat) the key is the place of the row on the page, and the list forgets those rows' open state whenever new rows arrive, so that another row never shows a detail the user opened for a different one. `ResetAll` closes every row.

Some combinations are not supported:

- `Virtualize`: virtualized rows need one fixed height and a detail row has none, so the detail template is ignored (no button, no detail) while `Virtualize` is true, in every render mode so that a prerender and the interactive page agree.
- `Tree`: a tree uses the expansion state for its child rows, so the detail template is ignored with a `Tree`.
- The compact summary view (`RowSummary`) draws no detail rows.
- A static render draws the buttons disabled and no detail: opening a row needs interactivity.

## Export rows as CSV or Excel

Goal: a button that downloads the list as a CSV file or an Excel workbook, exactly as the user sees it.

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="_orders" Label="Orders" Selectable="true">
    <KlyDataListExport TItem="Order" FileName="orders" CsvOptions="@(new DataListCsvOptions { Delimiter = ';' })" />
    <KlyDataListTable TItem="Order">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C2" />
        <KlyDataListFieldColumn TItem="Order" Field="placed" Title="Placed" Format="d" />
    </KlyDataListTable>
</KlyDataList>
```

The file has one column per visible column of the table, in the order the user sees them (pinned columns first and last, hidden ones left out, a column that only has a template skipped because it has no value), with the header of each. Values are formatted like the cells: the `Format` of the column and the culture of the page. A list with no declared columns exports the fields of its schema.

The button offers the rows it can reach, in a menu when there are several: **this page**, the **selection** (offered while a row is ticked, and it includes the rows ticked on other pages when the list keeps them: rows in memory, or `SelectionScope="DataListSelectionScope.AcrossPages"`) and **all results** (every row the search and filters match, the same "all" that bulk actions get). A list over a provider or a queryable never holds those rows, so "all results" is offered only when you give `LoadAll`, a function that receives the request without paging and facets and returns the rows, usually by calling your server:

```razor
<KlyDataListExport TItem="Order" LoadAll="LoadEveryOrderAsync" />

@code {
    private async Task<IReadOnlyList<Order>> LoadEveryOrderAsync(DataListRequest request, CancellationToken ct) =>
        await Http.GetFromJsonAsync<List<Order>>("/api/orders/export?" + ToQuery(request), ct) ?? [];
}
```

What the writer does, which matters when the file reaches Excel or LibreOffice:

- **Delimiter**: `;` when the decimal separator of the culture is a comma (French, German, Spanish, Italian), `,` otherwise, so the file opens in columns in that locale. Set `DataListCsvOptions.Delimiter` to override.
- **Quoting** follows RFC 4180: a field is quoted when it holds the delimiter, a quote (doubled), a line break, or starts or ends with a space. Lines end with CRLF.
- **Formula injection**: a text cell that starts with `=`, `+`, `-`, `@`, a tab or a carriage return gets an apostrophe in front, so a spreadsheet shows it instead of running it. Values of a known type (numbers, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `Guid`, `bool`) are not touched, so a negative number stays a number; everything else, enums and custom `IFormattable` types included, is treated as text, and a text column holding "-5" is prefixed. `ProtectFormulas = false` turns this off, which is only safe for data you wrote yourself.
- **Byte order mark**: the file starts with U+FEFF by default, which Excel needs to read accents as UTF-8. Set `Utf8Bom = false` for a consumer that does not skip it.

The export holds at most `MaxRows` rows (100,000 by default, whatever the source). A bigger one is refused before the rows are loaded when the source knows the count, with a message under the button and a `DataListExportTooLargeException` to `OnError`, because the file is built in memory on the server. A column that has a template but also a `Property`, or a `Key` that names a schema field, exports that value with the `Format` of the column.

The browser downloads the file by itself, through a small module of the package (`klyroo-table-download.js`), which receives the bytes as a stream (`DotNetStreamReference`), not as one big string in the interop message. To do something else with it, handle `OnExport`: it receives a `DataListExportResult` (file name, text, row count, scope, `ToBytes()`) and the browser download is skipped. That is the way to save the file in a .NET MAUI app, or to upload it. `OnError` receives an exception thrown by `LoadAll` or by your handler. A static render draws no export button.

From code, `DataListContext<T>` has `ExportRows(scope)`, `ExportHeaders()`, `ToCsv(rows, options)` and `ExportCsv(scope, options)`, and the headless `DataListCsv` class (in Klyroo.Table.Core) writes any header and rows with the same rules.

```csharp
using Klyroo.Table;

string csv = DataListCsv.Write(
    ["Customer", "Balance"],
    [
        ["Acme", new DataListCsvCell("-120.50", Trusted: true)],  // a number you formatted: written as it is
        ["=HYPERLINK(1)", "0"],                                    // text somebody typed: gets an apostrophe
    ],
    new DataListCsvOptions { Delimiter = ',', NewLine = DataListCsvNewLine.Lf, Utf8Bom = false });
```

A text converts to a `DataListCsvCell` by itself. Mark a cell `Trusted` only when the text comes from a typed value.

### Export an Excel workbook

`Format="DataListExportFormat.Xlsx"` makes the same button write an Excel workbook (`.xlsx`) instead of a CSV file. Place two buttons to offer both:

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="_orders" Label="Orders">
    <KlyDataListExport TItem="Order" FileName="orders" Label="CSV" />
    <KlyDataListExport TItem="Order" FileName="orders" Label="Excel" Format="DataListExportFormat.Xlsx"
                       XlsxOptions="@(new DataListXlsxOptions { SheetName = "Orders" })" />
    <KlyDataListTable TItem="Order">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C2" />
        <KlyDataListFieldColumn TItem="Order" Field="placed" Title="Placed" Format="d" />
    </KlyDataListTable>
</KlyDataList>
```

The workbook has the columns, rows and scopes of the CSV export, with what a spreadsheet does better:

- **Typed cells.** Numbers, booleans, dates (`DateOnly`, `DateTime`, `DateTimeOffset` at its own offset) and times (`TimeOnly`, `TimeSpan`) are stored as values, so the sheet sorts and adds them up. The `Format` of the column becomes the matching spreadsheet format in the culture of the page: `N2` is `#,##0.00`, `C2` the currency of the culture, `P1` a percentage, `d` the short date of the culture, a custom date pattern (`yyyy-MM-dd HH:mm`) its spreadsheet equivalent. A format with no equivalent (`X`) leaves the number in the general format. Anything else (text, enums, GUIDs) is written as the cell shows it.
- **No formula injection.** Text is stored as a string, never as a formula, so a value that starts with `=` stays text without an apostrophe.
- **A header that works.** The header row is bold, stays in view while the sheet scrolls (`FreezeHeader`) and has filter buttons (`AutoFilter`). The columns are as wide as the table's (`Width` of a column, in pixels, or the width the user dragged) or fit their header and first rows. With [column groups](#group-columns-under-a-shared-header), each level of groups is a header row with merged cells.
- **Streaming.** The rows go through a ZIP archive as they are written, and the button keeps the compressed file once in memory and streams it to the browser. `MaxRows` still bounds one export.

From code, `DataListContext<T>.WriteXlsxAsync(stream, rows, options)` writes the visible columns for any rows to any stream, and takes an `IAsyncEnumerable<T>` too, so a server endpoint can stream every result of a query straight into the response:

```csharp
app.MapGet("/orders.xlsx", async (HttpContext http, AppDb db, CancellationToken ct) =>
{
    http.Response.ContentType = DataListXlsx.MimeType;
    http.Response.Headers.ContentDisposition = "attachment; filename=orders.xlsx";
    var columns = new DataListXlsxColumn[] { new("Customer"), new("Total") { Format = "C2" }, new("Placed") { Format = "d" } };
    var rows = db.Orders.AsNoTracking().OrderBy(o => o.Placed).AsAsyncEnumerable()
        .Select(o => (IReadOnlyList<DataListCellValue>)[DataListCellValue.FromText(o.Customer), DataListCellValue.From(o.Total), DataListCellValue.From(o.Placed)]);
    await DataListXlsx.WriteAsync(http.Response.Body, columns, rows, new DataListXlsxOptions { SheetName = "Orders" }, ct);
});
```

`DataListXlsx` (in Klyroo.Table.Core, no dependency beyond the .NET libraries) writes a minimal, valid workbook: one sheet, inline strings, number formats, column widths, a frozen header, filter buttons and merged group headers. `DataListCellValue.From(value)` gives the cell of a typed value, and its `Kind` (a `DataListCellKind`) says how the sheet stores it. `OnExport` receives the workbook as a `DataListExportResult` whose `Format` is `Xlsx`: read it with `OpenRead()` (no copy) or `ToBytes()`; its `Content` is empty.

## Group rows, total columns and show a tree

Goal: collapsible groups, footer totals, and hierarchical rows.

Groups are visual: filtering, sorting, paging and actions still work on the flat rows, and the rows on screen are partitioned under collapsible headers. Create a grouping with `DataListGroupBy<Order>.By(o => o.Country)` (the value keeps its type: an enum groups in enum order, a number by value, with an optional `order` list and an `IEqualityComparer`), with `DataListGroupBy<Order>.ByField("country")` (a schema field), or with `new DataListGroupBy<Order, string>(o => o.Country) { ... }` to set the label, summary and collapsing in an initializer; the label and template receive a `DataListGroup<Order, string>` whose `Value` has the type of the key. Totals come from the `Summary` of a column, shown in a `tfoot` for the scope you choose:

```razor
@page "/orders/groups"

<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders">
    <KlyDataListTable TItem="Order" GroupBy="_groupBy" Summaries="_summaries">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListFieldColumn TItem="Order" Field="country" Title="Country" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End"
                           Summary="DataListSummaryKind.Sum" />
    </KlyDataListTable>
    <KlyDataListPagination TItem="Order" />
</KlyDataList>

@code {
    private sealed record Order(int Id, string Customer, string Country, decimal Total);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Country, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable()));

    private static readonly DataListGroupBy<Order, string> _groupBy = new(o => o.Country, order: ["France"])
    {
        Summary = g => $"{g.Items.Count} orders",
    };

    private static readonly DataListSummaries<Order> _summaries = new()
    {
        Scopes = [DataListSummaryScope.Page, DataListSummaryScope.Filtered],
    };

    private static readonly Order[] Orders =
    [
        new(1, "Acme", "France", 1200m),
        new(2, "Globex", "Germany", 800m),
        new(3, "Initech", "France", 450m),
    ];
}
```

`DataListSummaryScope.Page` totals the rows on screen, `Filtered` every row the search and filters match, and `Selection` the ticked rows. For rows in memory the filtered total is computed by the list. A list over a provider or a queryable holds only a page, so your source gives the filtered totals, [with the page](#totals-from-your-server) or through `DataListSummaries.ResolveAsync`. Without them the cell stays empty, and a warning in the log of a server in Development names the columns: the total of a page never shows as the total of every row. A `KlyDataListColumn` can also take a `SummaryValue` function (it returns the type of the column), and any column a `SummaryTemplate`. `ResolveAsync` returns a `DataListSummaryValue` per column key, which converts from a number or a text: `new Dictionary<string, DataListSummaryValue> { ["total"] = 1234.5m, ["customer"] = "9 customers" }`. The function receives a `DataListSummaryResolveContext<T>`, whose `Request` describes every row the list matches and whose `CancellationToken` stops a total that a newer one replaces. Without a `Summaries` object, a single filtered row appears as soon as any column declares a summary.

### Totals from your server

Goal: show the total of every matching row under a page of rows, in one round trip.

Return the totals with the page, in `DataListResult<T>.Summaries`: a `DataListSummaryEntry` per column key, made with `FromNumber` (shown with the `Format` of the column), `FromCount` (a number of rows) or `FromText` (shown as it is).

```razor
@page "/orders/totals"
@rendermode InteractiveServer

<KlyDataList TItem="Order" Schema="Schema" Provider="LoadAsync" Label="Orders">
    <KlyDataListTable TItem="Order">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
    </KlyDataListTable>
    <KlyDataListPagination TItem="Order" />
</KlyDataList>

@code {
    private sealed record Order(int Id, string Customer, decimal Total);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable().Filter(DataListFilter.Text()))
        .Field(o => o.Total, f => f.Sortable()));

    // Your database: 200 orders, shown page by page.
    private static readonly Order[] Orders = [.. Enumerable.Range(1, 200).Select(i => new Order(i, $"Customer {i % 9}", i * 10m))];

    private static ValueTask<DataListResult<Order>> LoadAsync(DataListRequest request, CancellationToken cancellationToken)
    {
        var page = Schema.ExecuteInMemory(Orders, request);
        // The same search and filters without paging: with a database, a SumAsync over the filtered query.
        var matching = Schema.ExecuteInMemory(Orders, request with { Paging = new DataListPaging.None() }).Items;
        return ValueTask.FromResult(page with
        {
            Summaries = new Dictionary<string, DataListSummaryEntry>
            {
                ["customer"] = DataListSummaryEntry.FromText($"{matching.Select(o => o.Customer).Distinct().Count()} customers"),
                ["total"] = DataListSummaryEntry.FromNumber(matching.Sum(o => o.Total)),
            },
        });
    }
}
```

The columns need no `Summary` here: a total for the key of a column is enough to draw the footer. Use `ResolveAsync` instead when the totals are slow and the rows should not wait for them; it wins over the totals of the result for the columns it returns. When "Load more" adds rows, the footer keeps the totals of the first result, so later pages need not compute them.

### Group headers and trees of your own

A layout of your own can reuse the header of a group, with its checkbox and its fold button. `KlyDataListGroupHeader` takes one of the `Groups()` of the list:

```razor
@inherits DataListPartBase<Order>

@foreach (var group in Context.Groups())
{
    <KlyDataListGroupHeader Group="group" />
    @if (!Context.IsGroupCollapsed(group))
    {
        <ul>@foreach (var order in group.Items) { <li>@order.Customer</li> }</ul>
    }
}
```

For hierarchical rows, give the table a `DataListTree<T>` and load only the top-level rows: each row carries its children. The table draws a chevron, rail connectors and the keyboard behavior (Enter or Space to toggle, ArrowRight and ArrowLeft to expand and collapse). A tree disables `GroupBy` and `RowSummary` on the table:

```razor
@page "/staff"

<KlyDataList TItem="Employee" Schema="Schema" Items="Staff" PagingMode="DataListPagingMode.None" Label="Staff">
    <KlyDataListTable TItem="Employee" Tree="_tree">
        <KlyDataListFieldColumn TItem="Employee" Field="name" Title="Name" />
        <KlyDataListFieldColumn TItem="Employee" Field="title" Title="Title" />
    </KlyDataListTable>
</KlyDataList>

@code {
    private sealed record Employee(int Id, string Name, string Title, IReadOnlyList<Employee>? Reports = null);

    private static readonly DataListSchema<Employee> Schema = DataListSchema.For<Employee>(s => s
        .RowKey(e => e.Id)
        .Field(e => e.Name, f => f.Sortable())
        .Field(e => e.Title));

    private static readonly DataListTree<Employee> _tree = new()
    {
        Children = e => e.Reports,
        DefaultExpandedDepth = 1,
        SelectionMode = DataListTreeSelectionMode.Roots,
    };

    private static readonly Employee[] Staff =
    [
        new(1, "Ada", "CTO", [new(2, "Grace", "Engineering manager", [new(3, "Alan", "Engineer")])]),
    ];
}
```

Search, filters, sort and paging apply to the top-level rows the source returns, and children travel with their parent; the list above turns paging off to show every root. `KlyDataList<TItem>.ExpandAll()`, `CollapseAll()` and `ResetExpansion()` control the expansion from code.

### Load the children of a tree row when it is expanded

Goal: a tree over a hierarchy that is too large to send with the page. Give the tree a `LoadChildrenAsync` in place of `Children`. The first time the user expands a row, the table calls it with a `DataListTreeLoadContext` (the `Item`, its `Depth` and the `Request` of the rows on screen), shows a loading line under the row and keeps the children for the next time. When it throws, the table shows a message with a "Try again" button under that row, logs the error, and the rest of the list keeps working:

```razor
@page "/folders"
@rendermode InteractiveServer
@inject FolderStore Store

<KlyDataList TItem="Folder" Schema="Schema" Provider="Store.RootsAsync" Label="Folders">
    <KlyDataListTable TItem="Folder" Tree="_tree" RowActions="_actions">
        <KlyDataListFieldColumn TItem="Folder" Field="name" Title="Name" />
    </KlyDataListTable>
</KlyDataList>

@code {
    // FolderStore is a service of your app: RootsAsync answers a DataListRequest, ChildrenAsync returns the subfolders of one folder.
    public sealed record Folder(int Id, string Name, int SubfolderCount);

    private DataListTree<Folder> _tree = default!;
    private IReadOnlyList<DataListRowAction<Folder>> _actions = [];

    private static readonly DataListSchema<Folder> Schema = DataListSchema.For<Folder>(s => s
        .RowKey(f => f.Id)
        .RowLabel(f => f.Name)
        .Field(f => f.Name, f => f.Sortable()));

    protected override void OnInitialized()
    {
        _tree = new()
        {
            // A folder without subfolders shows no chevron.
            HasChildren = f => f.SubfolderCount > 0,
            LoadChildrenAsync = (parent, cancellationToken) => Store.ChildrenAsync(parent.Item.Id, cancellationToken),
        };
        _actions =
        [
            new DataListRowAction<Folder>
            {
                Key = "add",
                Label = "Add a subfolder",
                OnExecute = async context =>
                {
                    await Store.AddAsync(context.Item.Id, context.CancellationToken);
                    await context.List.ReloadChildrenAsync(context.Key);
                },
            },
        ];
    }
}
```

- The schema needs a `RowKey`: the loaded children are kept by the key of their row. The keys are unique over the whole tree, not per parent.
- `HasChildren` is optional. Without it every row whose children are not loaded has a chevron, and one that turns out to have none says so.
- `ReloadChildrenAsync(key)`, on the list and on `DataListContext<T>`, loads the children of one row again and keeps the old ones on screen meanwhile. `IsLoadingChildren(key)` and `ChildrenError(key)` on the context tell the state of a row.
- A refresh of the list loads the children of the expanded rows again. New `Items` or a new `Queryable` drop the loaded children. The token is cancelled when the row leaves the list or the user leaves the page.
- "Expand all", `DefaultExpanded` and `DefaultExpandedDepth` only expand rows whose children are loaded. Otherwise one press could load the whole hierarchy, a request per row.
- Give `Children` as well when some rows arrive with their children: return them there, and `null` for a row whose children are still to load.
- Children load on an interactive page only. A static render shows the chevrons disabled.

## Page by cursor and virtualize a long table

Goal: a feed that loads the next page as the user scrolls, and a table that renders only the rows in view.

Cursor paging asks the source for the page after the last row seen, which stays fast and stable on large tables and when rows are added. It needs a `RowKey` in the schema, because the key breaks ties between equal sort values. Set `PagingMode` to `Cursor` and place a `KlyDataListInfiniteLoader`; `Virtualize` on the table keeps the number of rendered rows small:

```razor
@page "/events"

<KlyDataList TItem="LogEvent" Schema="Schema" Items="Events" PagingMode="DataListPagingMode.Cursor" Label="Events">
    <KlyDataListTable TItem="LogEvent" Virtualize="true">
        <KlyDataListFieldColumn TItem="LogEvent" Field="id" Title="#" Width="90" />
        <KlyDataListFieldColumn TItem="LogEvent" Field="message" Title="Message" />
    </KlyDataListTable>
    <KlyDataListInfiniteLoader TItem="LogEvent" />
</KlyDataList>

@code {
    private sealed record LogEvent(int Id, string Message);

    private static readonly DataListSchema<LogEvent> Schema = DataListSchema.For<LogEvent>(s => s
        .RowKey(e => e.Id)
        .Field(e => e.Id, f => f.Sortable())
        .Field(e => e.Message)
        .DefaultSort(e => e.Id)
        .DefaultPageSize(50));

    private static readonly LogEvent[] Events = [.. Enumerable.Range(1, 5000).Select(i => new LogEvent(i, $"Event {i}"))];
}
```

Virtualization is interactive only (static renders and prerenders draw every loaded row), uses fixed single-line row heights from the density (36, 44 or 60 px, or `ItemSize`), and puts the table in a scroll box of its own (`max-h-[32rem]` by default, change it with `Ui` or the theme). It is skipped while the table shows groups, a tree or the phone summary rows. Statically rendered, the infinite loader is a link to the next cursor, so paging works without JavaScript. Use `DataListPagingMode.None` to load every matching row at once, only for lists you know are small or virtualized.

A cursor names a row, so the list can also go back. Set `BackwardPaging="true"` on the list and the infinite loader shows a **Previous page** control while rows come before the first one on screen; it replaces the rows with the page before them (`DataListPaging.Cursor.Backward` in the request), and **Load more** goes on forward from there. The state holds that page in `DataListState.Before`, the cursor of the row it ends before (its `Cursor` is then empty), and the address under `cb` instead of `c`, so the Back button and a shared link return to it; a list without the option never reads or writes `cb`. A state change of your own that sets `Cursor = null` to go back to the first rows should clear `Before` too. The source has to fill `DataListResult<T>.PreviousCursor` and answer `DataListPaging.Cursor.Before`, which `Items` and a `Queryable` do:

```razor
<KlyDataList TItem="LogEvent" Schema="Schema" Provider="LoadAsync" PagingMode="DataListPagingMode.Cursor" BackwardPaging="true" Label="Events">
    <KlyDataListTable TItem="LogEvent">...</KlyDataListTable>
    <KlyDataListInfiniteLoader TItem="LogEvent" Auto="false" />
</KlyDataList>
```

A part of your own calls `Context.LoadPrevious()` when `Context.HasPrevious` is true, or links to `Context.PreviousHref` in a static render.

To move through a long table with the keyboard, set `KeyboardNavigation="DataListKeyboardNavigation.Grid"` on it. The table becomes an ARIA grid with one cell in the Tab order: the arrows move from cell to cell, Home and End go to the ends of the row (with Ctrl, to the first and last row), PageUp and PageDown move by a screen of rows, and Enter or Space on a cell of a row with `OnRowClick` activates it. A virtualized table scrolls to a row that is not rendered yet and focuses it once it is. Fields, menus, column resize handles and the toggles of trees and detail rows keep their own keys, and controls inside a cell stay in the Tab order. The mode is off by default and interactive only.

## Let users choose their columns

Goal: users show, hide, reorder, pin and resize columns, and keep their choice.

Place a `KlyDataListColumnPanel` in the list, turn on `Resizable` on the table, and give the list a `PreferencesKey`. The key names where the choices are saved: a grouped cookie (`klyroo-dl-cols`) in a browser, or `localStorage` in a .NET MAUI Blazor Hybrid web view, which has no server to read a cookie.

```razor
@page "/orders/columns"

<KlyDataList TItem="Order" Schema="Schema" Items="Orders" PreferencesKey="orders" Label="Orders">
    <div class="flex justify-end">
        <KlyDataListColumnPanel TItem="Order" />
    </div>
    <KlyDataListTable TItem="Order" Resizable="true">
        <KlyDataListFieldColumn TItem="Order" Field="id" Title="#" Width="80" Pinned="DataListPin.Start" Required="true" />
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" Width="220" />
        <KlyDataListFieldColumn TItem="Order" Field="country" Title="Country" Visible="false" />
        <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
    </KlyDataListTable>
</KlyDataList>

@code {
    private sealed record Order(int Id, string Customer, string Country, decimal Total);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Id, f => f.Sortable())
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Country, f => f.Sortable())
        .Field(o => o.Total, f => f.Sortable()));

    private static readonly Order[] Orders = [new(1, "Acme", "France", 1200m), new(2, "Globex", "Germany", 800m)];
}
```

A pinned column sticks from the `sm` breakpoint up and needs a width (150 px when you give none). `Required` keeps a column from being hidden, moved or pinned from the panel. The cookie is capped at 3,000 characters across up to 32 lists, 600 per list, with the least recently updated list evicted first; two lists cannot share a `PreferencesKey`. A statically rendered list or a prerender reads the cookie from the request only when the server project calls `AddKlyrooServer()` from the `Klyroo.UI.Server` package. Without it, those renders paint the default columns and the interactive render then applies the user's choice, and the list logs one warning in Development.

To build a panel of your own, read `DataListContext<T>.ColumnStates`: one `DataListColumnState` per column, with its title, visibility, pin and width. `SetColumnVisible`, `MoveColumn`, `SetColumnPinned`, `SetColumnWidth` and `ResetColumns` change them, and the list saves the result like a change made in its own panel.

### Save the preferences with the account of the user

Goal: the columns a user chose follow them to another browser. Implement `IDataListPreferencesStore`, register it, and every list with a `PreferencesKey` uses it in place of the cookie:

```csharp
using System.Security.Claims;
using System.Text.Json;
using Klyroo.Table;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

// builder.Services.AddScoped<IDataListPreferencesStore, AccountPreferencesStore>();
public sealed class AccountPreferencesStore(IDbContextFactory<AppDbContext> contexts, AuthenticationStateProvider authentication) : IDataListPreferencesStore
{
    public async ValueTask<DataListPreferences?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        if (await UserIdAsync() is not { } user) return null;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.ListPreferences.FindAsync([user, key], cancellationToken);
        return row is null ? null : JsonSerializer.Deserialize<DataListPreferences>(row.Json);
    }

    public async ValueTask SaveAsync(string key, DataListPreferences preferences, CancellationToken cancellationToken)
    {
        if (await UserIdAsync() is not { } user) return;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var row = await db.ListPreferences.FindAsync([user, key], cancellationToken);
        if (preferences.IsEmpty)
        {
            // The user went back to the defaults.
            if (row is not null) db.Remove(row);
        }
        else
        {
            if (row is null) db.Add(row = new ListPreference { UserId = user, ListKey = key });
            row.Json = JsonSerializer.Serialize(preferences);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<string?> UserIdAsync() =>
        (await authentication.GetAuthenticationStateAsync()).User.FindFirstValue(ClaimTypes.NameIdentifier);
}
```

- `DataListPreferences` holds the order, visibility, pins and widths of the columns, the compact view of a `RowSummary` and the folded groups: what the user changed, not the defaults of the page. Search, filters, sort, page and layout stay in the address.
- The list asks the store once, before it loads its rows, so keep `LoadAsync` fast. A prerender asks it and hands the answer to the interactive render.
- It saves half a second after the last change, one save at a time and always the latest state. Leaving the page saves at once what was waiting.
- A store that throws is logged and the list goes on. When the load failed, the list loads again before it saves, so an outage does not erase what the store has.
- For one list only, pass an instance: `<KlyDataList PreferencesKey="orders" PreferencesStore="_store" ... />`. It wins over the registered one.
- In a WebAssembly app the store runs in the browser: register one that calls your API in the client project, and the one above in the server project for the prerender.

## Write a part of your own

Goal: a control the package does not have, placed inside a list and always in step with it.

Derive from `DataListPartBase<TItem>`. It gives the component the `Context` of the list (a `DataListContext<TItem>`: the rows, the state, the selection and the methods that change them) and renders it again when the list changes:

```razor
@* OnlyBigOrders.razor *@
@inherits DataListPartBase<Order>

<KlyButton Label="@($"Over 1,000 ({Context.Rows.Count(o => o.Total > 1000m)} on this page)")"
           Variant="KlyButtonVariant.Outline" OnClick="Apply" />

@code {
    private void Apply() => Context.SetState(state => state with
    {
        Filters = [.. state.Filters.Where(f => f.Key != "total"), new FilterRule("total", FilterOperator.Gt, new FilterValue.Number(1000m))],
        Page = 1,
    });
}
```

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders">
    <OnlyBigOrders />
    <KlyDataListTable TItem="Order">...</KlyDataListTable>
</KlyDataList>
```

- `SetState` receives a function, so two parts that change the list in the same event do not lose each other's change. The change goes through the URL like any other.
- `TableMessages` has the texts of the package in the language of the page.
- A static render has no events. Use `Context.HrefWith(change)`, which gives the address of the same change, when your part must work there. It is `null` when the list does not write its state to the URL.

The other base classes are `KlyDataListColumnBase<TItem>`, which every kind of column shares, and `KlyTableComponentBase`, for a component of the package that does not belong to a list.

## Group columns under a shared header

Goal: a header of two or more rows, where one cell names the columns below it ("Address" over "City" and "Country").

Place the columns in a `KlyDataListColumnGroup`. Groups nest: each level is one more header row.

```razor
@page "/orders/grouped-header"

<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders">
    <KlyDataListTable TItem="Order">
        <KlyDataListFieldColumn TItem="Order" Field="customer" Title="Customer" />
        <KlyDataListColumnGroup TItem="Order" Title="Delivery">
            <KlyDataListFieldColumn TItem="Order" Field="city" Title="City" />
            <KlyDataListFieldColumn TItem="Order" Field="country" Title="Country" />
        </KlyDataListColumnGroup>
        <KlyDataListColumnGroup TItem="Order" Title="Amounts">
            <KlyDataListFieldColumn TItem="Order" Field="total" Title="Total" Format="C0" Align="DataListAlign.End" />
            <KlyDataListColumnGroup TItem="Order" Title="Tax">
                <KlyDataListFieldColumn TItem="Order" Field="rate" Title="Rate" Format="P0" Align="DataListAlign.End" />
                <KlyDataListFieldColumn TItem="Order" Field="tax" Title="Amount" Format="C0" Align="DataListAlign.End" />
            </KlyDataListColumnGroup>
        </KlyDataListColumnGroup>
    </KlyDataListTable>
</KlyDataList>

@code {
    private sealed record Order(int Id, string Customer, string City, string Country, decimal Total, decimal Rate, decimal Tax);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.City)
        .Field(o => o.Country)
        .Field(o => o.Total, f => f.Sortable())
        .Field(o => o.Rate)
        .Field(o => o.Tax));

    private static readonly Order[] Orders = [new(1, "Acme", "Lyon", "France", 1200m, 0.2m, 240m)];
}
```

- **The header is a real table header.** A group cell spans its columns (`colspan`, `scope="colgroup"`), a column with fewer levels of groups spans the rows below its last group (`rowspan`), and each body cell lists its group cells and its column cell in its `headers` attribute, so a screen reader reads "Amounts, Tax, Rate, 20 %". `KeyboardNavigation="Grid"` moves through the header by the columns you see, and a virtualized table counts the header rows in `aria-rowcount`.
- **The columns stay columns.** They sort, hide, move, pin and resize one by one. When a move, a pin or a hidden column splits a group, the group cell is drawn over each run of adjacent columns.
- **Styling.** `Class` and `Align` (centered by default) style one group, `HeaderTemplate` replaces its text, and `DataListUi.Header.GroupCell` styles every group cell.
- **Export.** In an `.xlsx` export each level of groups is a header row with merged cells. A CSV file keeps one header row of column titles.

A table without groups renders exactly as before: one header row, no ids and no `headers` attributes.

## Change the texts, the look and the delays

Goal: other wording, other classes, a longer search delay.

The options of the package are set in the delegate of `AddKlyrooTable`, in code shared by the server and the WebAssembly client. `Messages` changes the texts of a locale, `DataList` and `DataListEmpty` are the component themes (their `Slot` method appends classes to a slot), and `SearchDebounce` sets the delay in milliseconds before the search field searches (300 by default; Enter searches at once):

```csharp
// Program.cs
using Klyroo.Table;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKlyrooTable(table =>
{
    table.SearchDebounce = 500;
    table.Messages("en", m => m with { Refresh = "Reload", ClearFilters = "Reset filters" });
    table.DataList.Slot("tableRoot", "shadow-sm");
});
```

Messages and themes become read-only the first time a component resolves them, so change them before the app renders; changing them later throws an `InvalidOperationException`. Twelve locales are built in (`ar`, `de`, `en`, `es`, `fr`, `it`, `ja`, `nl`, `pt`, `pt-BR`, `ru`, `zh-Hans`), and only English, French and German are reviewed by a native speaker: change the others the same way if their wording is wrong for you. The locale follows the one of Klyroo.UI.

Each table of texts is a `KlyTableMessages`, and `KlyTableLocales` holds the built-in ones, so a test can check a text without copying it: `Assert.Contains(KlyTableLocales.Fr.ClearFilters, cut.Markup)`.

For one list, `Ui` adds classes to any slot, merged with the theme classes. `Root` is the outer element; the other slots are grouped by area:

```razor
<KlyDataList TItem="Order" Schema="Schema" Items="Orders" Density="DataListDensity.Compact"
             Ui="@(new DataListUi { Root = "gap-6", Toolbar = new() { ResultCount = "font-medium" }, Table = new() { Cell = "py-1" } })" />

@code {
    private sealed record Order(int Id, string Customer);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable()));

    private static readonly Order[] Orders = [new(1, "Acme")];
}
```

| Property of `DataListUi` | Type | What it styles |
|---|---|---|
| `Toolbar` | `DataListToolbarUi` | search, result count, refresh, export, layout switch, view toggle, bulk actions menu |
| `Table` | `DataListTableUi` | the table, its rows and cells, the empty state, the placeholders, the progress line |
| `Header` | `DataListHeaderUi` | header cells, sort buttons, column menus, resize handles, column groups |
| `FilterRow` | `DataListFilterRowUi` | the filter fields under the header |
| `Footer` | `DataListFooterUi` | the summary rows at the foot of the table |
| `Groups` | `DataListGroupsUi` | the headers of the row groups |
| `Tree` | `DataListTreeUi` | rails, chevrons, and the loading and error lines of a tree |
| `Detail` | `DataListDetailUi` | detail rows and their buttons |
| `Editing` | `DataListEditingUi` | cell editors and their messages |
| `Grid` | `DataListGridUi` | the cards |
| `RowSummary` | `DataListRowSummaryUi` | the compact rows of a `RowSummary` |
| `Pagination` | `DataListPaginationUi` | pagination and page size |
| `InfiniteLoader` | `DataListInfiniteLoaderUi` | the loader of a list that pages by cursor |
| `Filters` | `DataListFiltersUi` | filter tags, the add filter menu, the popover of an editor |
| `FilterEditor` | `DataListFilterEditorUi` | the fields and options of a filter editor |
| `FilterPanel` | `DataListFilterPanelUi` | the filter panel |
| `Selection` | `DataListSelectionUi` | the checkbox column and the selection bar |
| `RowActions` | `DataListRowActionsUi` | the buttons and menu of a row |
| `Sheet` | `DataListSheetUi` | the row actions sheet of a phone |
| `Columns` | `DataListColumnsUi` | the columns panel |
| `Sort` | `DataListSortUi` | the sort menu |

A part takes its own `Ui` too, for what it draws itself. An area is a record, so a set you use in several places can be a field, and `with` changes one class of it:

```csharp
public static class ListStyles
{
    public static readonly DataListTableUi DenseTable = new() { Cell = "py-1", Row = "hover:bg-transparent" };

    public static readonly DataListUi Dense = new()
    {
        Table = DenseTable,
        Header = new DataListHeaderUi { Cell = "py-1", SortIconActive = "text-(--klyroo-primary-text)" },
        Pagination = new DataListPaginationUi { Root = "text-xs" },
    };

    public static readonly DataListUi DenseWithRails = Dense with { Tree = new DataListTreeUi { Toggle = "size-5" } };
}
```

For every list of the app, the theme of `AddKlyrooTable` (`table.DataList.Slot("tableRoot", ...)`, above) uses the names of the slots, which do not follow these areas.

## Test your lists

Goal: fast tests for your schema and tree without a browser, and component tests with bUnit.

The tree and the schema are plain objects, so an xUnit test needs nothing else:

```csharp
using Klyroo.Query;
using Klyroo.Table;
using Xunit;

public sealed class TreeTests
{
    private sealed record Employee(int Id, string Name, IReadOnlyList<Employee>? Reports = null);

    [Fact]
    public void Nodes_carry_their_depth_and_skip_duplicate_keys()
    {
        var schema = DataListSchema.For<Employee>(s => s.RowKey(e => e.Id));
        var tree = new DataListTree<Employee> { Children = e => e.Reports };
        var duplicate = new Employee(3, "Duplicate");
        Employee[] roots = [new(1, "Ada", [new(3, "Alan"), duplicate])];

        var (_, nodes) = tree.BuildTree(roots, schema);

        Assert.Equal(["Ada", "Alan"], nodes.Select(n => n.Item.Name));
        Assert.Equal([0, 1], nodes.Select(n => n.Depth));
    }
}
```

`DataListController<T>` is the loading engine behind `KlyDataList`: a plain class that turns a `DataListState` into a request, runs your provider, ignores a result a newer load replaced, and keeps the previous rows while the next ones load. Test your provider and schema with it, no renderer needed:

```csharp
using Klyroo.Query;
using Klyroo.Table;
using Xunit;

public sealed class ControllerTests
{
    private sealed record Order(int Id, string Customer, decimal Total);

    [Fact]
    public async Task Loads_the_first_page_sorted_by_the_default_sort()
    {
        var schema = DataListSchema.For<Order>(s => s
            .RowKey(o => o.Id)
            .Field(o => o.Total, f => f.Sortable())
            .DefaultSort(o => o.Total, descending: true)
            .DefaultPageSize(2));
        Order[] orders = [new(1, "Acme", 100m), new(2, "Globex", 300m), new(3, "Initech", 200m)];
        using var controller = new DataListController<Order>(schema, schema.InMemoryProvider(orders));

        await controller.LoadAsync(schema.DefaultState);

        Assert.Equal([2, 3], controller.Rows.Select(o => o.Id));
        Assert.Equal(3, controller.Result?.TotalCount);
    }
}
```

For components, use [bUnit](https://bunit.dev/). Register the services before you render, set an interactive renderer, and turn `UrlSync` off, because a test host has no address to write to. `JSInterop.Mode = JSRuntimeMode.Loose` lets the components call their browser helpers without a setup for each call:

```csharp
using Bunit;
using Klyroo.Query;
using Klyroo.Table;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class OrderListTests : BunitContext
{
    private sealed record Order(int Id, string Customer);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable()));

    [Fact]
    public void Renders_one_row_per_order()
    {
        Services.AddKlyrooTable();
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo("Server", true));
        Order[] orders = [new(1, "Acme"), new(2, "Globex")];

        var cut = Render<KlyDataList<Order>>(p => p
            .Add(x => x.Schema, Schema)
            .Add(x => x.Items, orders)
            .Add(x => x.UrlSync, false));

        Assert.Equal(2, cut.FindAll("tbody tr").Count);
        Assert.Contains("Acme", cut.Markup);
    }
}
```

bUnit locks `Services` at the first render, so register everything before it. The test project is a Razor SDK project (`Microsoft.NET.Sdk.Razor`) when you write component tests with Razor syntax; plain C# tests like the one above also work in a standard test project that references `Klyroo.Table`.
