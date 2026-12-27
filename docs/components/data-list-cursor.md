# DataListCursor

Keyset cursor paging with an infinite loader (automatic scroll sentinel or manual Load more, inline retry on error, link fallback in static SSR) and opt-in row virtualization.

## Examples

### Cursor paging (manual)

PagingMode=Cursor uses keyset cursors (the schema needs a RowKey for in-memory or Queryable sources). KlyDataListInfiniteLoader with Auto=false appends each page when Load more is clicked, updates the result count, and announces "No more items" at the end. Changing the search or the sort resets the cursor to the first page. Statically rendered, Load more is a link (?cur.c=...) paired with Back to start once past the first page.

```razor demo="DataListCursorExample"
@using Klyroo.Query

@* Cursor paging with a manual Load more button: each click appends the next page in place (10, then 20, then 25), and sorting or searching restarts from the first page.
   Statically rendered, Load more is a link to the next cursor (?cur.c=...), paired with a Back to start link once past the first page. *@
<div class="w-full" data-testid="list-cursor">
    <KlyDataList TItem="Invoice" Label="Invoices with cursor paging" Schema="InvoiceData.Schema" Items="_items" PagingMode="DataListPagingMode.Cursor" UrlKey="cur">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListSearch />
            <div class="flex items-center gap-2">
                <KlyDataListResultCount />
                <KlyDataListRefresh />
            </div>
        </div>
        <KlyDataListErrorState />
        <KlyDataListTable Caption="Invoices with cursor paging">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="customer" />
            <KlyDataListFieldColumn Field="status" />
            <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
        </KlyDataListTable>
        <KlyDataListInfiniteLoader Auto="false" ShowEnd="true" />
    </KlyDataList>
</div>

@code {
    private static readonly Invoice[] _items = InvoiceData.All[..25];
}
```

### Infinite scroll and load-more error

With Auto=true (the default), KlyDataListInfiniteLoader wraps KlyInfiniteScroll with a 320 px root margin (configurable via Root and RootMargin) and appends pages as the sentinel enters the viewport. When loading the next page fails (?failmore=1), the rows loaded so far stay on screen and an inline alert offers Retry (or a custom ErrorTemplate).

```razor demo="DataListCursorAutoExample"
@using Klyroo.Query
@inject NavigationManager Navigation

@* Automatic infinite scroll inside a scrollable container: scrolling near the bottom loads the next cursor page.
   Adding ?failmore=1 makes the first load-more request fail once so the inline error and Retry button can be tried while keeping the loaded rows. *@
<div class="w-full" data-testid="list-cursor-auto">
    <KlyDataList TItem="Invoice" Label="Invoices with infinite scroll" Schema="InvoiceData.Schema" Provider="LoadAsync" PagingMode="DataListPagingMode.Cursor" UrlKey="inf">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListResultCount />
            <KlyDataListRefresh />
        </div>
        <KlyDataListErrorState />
        <div class="max-h-72 overflow-y-auto rounded-(--klyroo-radius) border border-(--klyroo-border)" data-testid="cursor-scroll">
            <KlyDataListTable Caption="Invoices with infinite scroll" Class="border-0 rounded-none">
                <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
                <KlyDataListFieldColumn Field="customer" />
                <KlyDataListFieldColumn Field="status" />
                <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
            </KlyDataListTable>
            <KlyDataListInfiniteLoader Root="[data-testid='cursor-scroll']" RootMargin="0px 0px 40px 0px" ShowEnd="true" />
        </div>
    </KlyDataList>
</div>

@code {
    private static readonly Invoice[] _items = InvoiceData.All[..35];
    private bool _failedOnce;

    private ValueTask<DataListResult<Invoice>> LoadAsync(DataListRequest request, CancellationToken cancellationToken)
    {
        if (request.Paging is DataListPaging.Cursor { After: not null } && !_failedOnce && new Uri(Navigation.Uri).Query.Contains("failmore=1", StringComparison.Ordinal))
        {
            _failedOnce = true;
            throw new InvalidOperationException("Temporary load-more error.");
        }
        return ValueTask.FromResult(InvoiceData.Schema.ExecuteInMemory(_items, request));
    }
}
```

### Virtualized rows

PagingMode=None loads every matching row without a pagination footer, and Virtualize=true on KlyDataListTable renders only the rows around the scroll viewport with Blazor's Virtualize (tr spacers, sticky header, single-line fixed row heights matching DataListDensity: 36, 44 or 60 px, aria-rowcount and aria-rowindex). Virtualization is interactive only: static renders and prerenders draw regular rows.

```razor demo="DataListVirtualizedExample"
@using Klyroo.Query

@* Virtualized table with PagingMode.None: 200 rows loaded at once, only the rows around the scroll viewport are mounted in the DOM (with tr spacers, sticky header, aria-rowcount and aria-rowindex).
   Statically rendered, virtualization stays off and the regular table rows are drawn. *@
<div class="w-full" data-testid="list-virtualized">
    <KlyDataList TItem="Invoice" Label="Virtualized invoices" Schema="InvoiceData.Schema" Items="_items" PagingMode="DataListPagingMode.None" UrlKey="virt">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListSearch />
            <KlyDataListResultCount />
        </div>
        <KlyDataListTable Caption="Virtualized invoices" Virtualize="true">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="customer" />
            <KlyDataListFieldColumn Field="status" />
            <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
        </KlyDataListTable>
    </KlyDataList>
</div>

@code {
    private static readonly Invoice[] _items = InvoiceLargeData.All[..200];
}
```

### Virtualized rows with cursor paging

PagingMode=Cursor and Virtualize=true work together, with the automatic loader: the table scrolls in a box of its own, so the loader is drawn inside that box, after the last row, and its observer watches the box (a loader after the box would stay in view while the rows scroll, and never ask for more than the second page). Scrolling to the end of what is loaded appends the next page; the table keeps one window of rows in the DOM whatever the number of pages. Refresh (and RefreshOnSuccess of a row or bulk action) loads the pages that are on screen again, one after the other from the first cursor, up to 20 pages, and keeps the scroll position and the ticked rows; if one of those requests fails the list goes back to its first page. Rows with a repeated row key on a later page are dropped (the first copy is kept). A list opened at a cursor (?vc.c=...) shows a Back to start button, interactive or static. When the focus was in a row that leaves the window while scrolling, it returns to the same control of the row when the row comes back into view (unless the user moved on). Statically rendered the rows are not virtualized and the loader is a link.

```razor demo="DataListVirtualCursorExample"
@using Klyroo.Query

@* Virtualized rows with cursor paging and the automatic loader: only the rows around the viewport are mounted, and the loader is drawn inside the scroll box of the table, after the last row, so scrolling to the end of
   what is loaded appends the next page of 20 (up to 600 invoices). Rows can be ticked: the box of a row that scrolls out of the window gives its focus back when the row comes into view. Statically rendered, the rows are
   not virtualized and the loader is a link to the next cursor. *@
<div class="w-full" data-testid="list-virtual-cursor">
    <KlyDataList TItem="Invoice" Label="Virtualized invoices with cursor paging" Schema="InvoiceCursorData.Schema" Items="_items" PagingMode="DataListPagingMode.Cursor" UrlKey="vc" Selectable="true">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListSearch />
            <div class="flex items-center gap-2">
                <KlyDataListResultCount />
                <KlyDataListRefresh />
            </div>
        </div>
        <KlyDataListErrorState />
        <KlyDataListTable Caption="Virtualized invoices with cursor paging" Virtualize="true">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="customer" />
            <KlyDataListFieldColumn Field="status" />
            <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
        </KlyDataListTable>
        <KlyDataListInfiniteLoader ShowEnd="true" />
    </KlyDataList>
</div>

@code {
    private static readonly Invoice[] _items = InvoiceLargeData.All;
}
```

### Go back a page

BackwardPaging=true lets a list paged by cursor go back: opened at a later page, from the link above it (a notification or a shared address does the same), the list shows a Previous page control while rows come before the first one on screen. It loads the page before them (DataListPaging.Cursor.Backward in the request) and replaces the rows, and Load more goes on forward from there. The provider here is an API of your own whose cursor is the number of an invoice: it answers the page after a cursor or, backward, the page before it, and fills PreviousCursor and NextCursor. The address holds a page loaded backward under back.cb instead of back.c, so Back and a shared link return to it, and a sort, a filter or Back to start clears both. Statically rendered, Previous page and Load more are links.

```razor demo="DataListCursorBackExample"
@using System.Globalization
@using Klyroo.Query
@inject NavigationManager Navigation

@* BackwardPaging lets a list paged by cursor go back. Open it at a later page (the link below, as a notification would) and Previous page shows the rows before the
   first one on screen; Load more goes on forward from there. The provider is an API of your own: its cursor is the number of an invoice, the page after it or,
   backward, the page before it, and it says whether rows come before (PreviousCursor) and after (NextCursor). The address keeps the page under back.c, or back.cb
   for a page loaded backward, so Back and a shared link return to it. Statically rendered, both controls are links. *@
<div class="flex w-full flex-col gap-3" data-testid="list-cursor-back">
    <KlyLink Href="@Navigation.GetUriWithQueryParameter("back.c", "30")" data-testid="list-cursor-back-jump">Open at invoice 31</KlyLink>
    <KlyDataList TItem="Invoice" Label="Invoices, back and forth" Schema="Schema" Provider="LoadAsync" PagingMode="DataListPagingMode.Cursor" BackwardPaging="true"
                 UrlKey="back" ResultJson="DemoJson.Default.DataListResultInvoice">
        <KlyDataListTable Caption="Invoices, back and forth">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="customer" />
            <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
        </KlyDataListTable>
        <KlyDataListInfiniteLoader Auto="false" ShowEnd="true" />
    </KlyDataList>
</div>

@code {
    private static readonly IReadOnlyList<Invoice> Invoices = InvoiceData.All[..60];

    private static readonly DataListSchema<Invoice> Schema = DataListSchema.For<Invoice>(s => s
        .RowKey(i => i.Id)
        .RowLabel(i => $"Invoice {i.Id}")
        .Field(i => i.Id)
        .Field(i => i.Customer)
        .Field(i => i.Amount)
        .DefaultPageSize(10));

    private static ValueTask<DataListResult<Invoice>> LoadAsync(DataListRequest request, CancellationToken cancellationToken)
    {
        var paging = (DataListPaging.Cursor)request.Paging;
        static int Number(string cursor) => int.Parse(cursor, CultureInfo.InvariantCulture);
        // Backward: the last rows before the cursor (FromEnd without a cursor: the last page). Forward: the first rows after it.
        List<Invoice> page = paging.FromEnd || paging.Before is not null
            ? [.. Invoices.Where(i => paging.Before is null || i.Id < Number(paging.Before)).TakeLast(paging.Take)]
            : [.. Invoices.Where(i => paging.After is null || i.Id > Number(paging.After)).Take(paging.Take)];
        string? Cursor(Invoice? row) => row?.Id.ToString(CultureInfo.InvariantCulture);
        return ValueTask.FromResult(new DataListResult<Invoice>(page, NextCursor: page.Count > 0 && page[^1].Id < Invoices[^1].Id ? Cursor(page[^1]) : null)
        {
            PreviousCursor = page.Count > 0 && page[0].Id > Invoices[0].Id ? Cursor(page[0]) : null,
        });
    }
}
```

## API

### `KlyDataListInfiniteLoader<TItem>`

Cursor paging: loads the next page when the user scrolls near the end of the list ( Auto ) or clicks Load more. Statically rendered, the button is a link to the next cursor. Use it with Cursor .

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Auto` | `bool` | `true` | Automatically loads the next page when the sentinel approaches the viewport ( true by default). Set to false for a manual Load more button only. |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Label` | `string` |  | Text of the Load more button. Defaults to the localized "Load more". |
| `Root` | `string` |  | Optional CSS selector of the scrolling element when Auto is true . Without it, watches the closest scrollable ancestor or the viewport; next to a table with Virtualize the loader is drawn inside the scrolling box of the table and watches it. |
| `RootMargin` | `string` | `"0px 0px 320px 0px"` | Margin of the IntersectionObserver when Auto is true ( "0px 0px 320px 0px" by default). |
| `ShowEnd` | `bool` | `false` | Shows the localized "No more items" text once the last page has been loaded. It is announced to assistive technologies either way. |
| `Ui` | `DataListUi` |  | Per-instance classes for each slot. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `ErrorTemplate` | `RenderFragment<DataListContext<TItem>>` | Custom content shown when loading the next page fails (replaces the default message and Retry button). |

#### Ui slots

`Ui` takes a `DataListUi` with one class string per slot, merged after the theme.

| Slot | Styles |
| :--- | :--- |
| `Root` | The outer element of the list. Classes given here are merged with the theme classes of the slot. |
| `Toolbar` | The row that holds the search field, the result count and the refresh button in the default layout. Classes given here are merged with the theme classes of the slot. |
| `Search` | The search form of KlyDataListSearch`1 . Classes given here are merged with the theme classes of the slot. |
| `SearchField` | The wrapper around the search input and its clear button. Classes given here are merged with the theme classes of the slot. |
| `SearchInput` | The search input. Classes given here are merged with the theme classes of the slot. |
| `SearchClear` | The button that clears the search text. Classes given here are merged with the theme classes of the slot. |
| `SearchClearIcon` | The icon of the clear button of the search field. Classes given here are merged with the theme classes of the slot. |
| `SearchSubmit` | The submit button of the search form, shown in a statically rendered list. Classes given here are merged with the theme classes of the slot. |
| `ResultCount` | The text that gives the number of results. Classes given here are merged with the theme classes of the slot. |
| `Refresh` | The refresh button of KlyDataListRefresh`1 . Classes given here are merged with the theme classes of the slot. |
| `RefreshIcon` | The icon of the refresh button. Classes given here are merged with the theme classes of the slot. |
| `TableRoot` | The scrolling region around the table. Classes given here are merged with the theme classes of the slot. |
| `Table` | The table element. Classes given here are merged with the theme classes of the slot. |
| `Caption` | The visually hidden caption of the table. Classes given here are merged with the theme classes of the slot. |
| `Thead` | The table header section. Classes given here are merged with the theme classes of the slot. |
| `Tr` | A table row. Classes given here are merged with the theme classes of the slot. |
| `Th` | A header cell. Classes given here are merged with the theme classes of the slot. |
| `SortButton` | The button of a header cell that sorts by its column. Classes given here are merged with the theme classes of the slot. |
| `SortIcon` | The sort direction icon of a header cell. Classes given here are merged with the theme classes of the slot. |
| `Tbody` | The table body. Classes given here are merged with the theme classes of the slot. |
| `Td` | A body cell. Classes given here are merged with the theme classes of the slot. |
| `Empty` | The cell that holds the empty state of the table. Classes given here are merged with the theme classes of the slot. |
| `Skeleton` | A placeholder bar shown in a cell while the first rows load. Classes given here are merged with the theme classes of the slot. |
| `Pagination` | The container of KlyDataListPagination`1 . Classes given here are merged with the theme classes of the slot. |
| `PageSize` | The page size picker with its label. Classes given here are merged with the theme classes of the slot. |
| `PageSizeLabel` | The label of the page size picker. Classes given here are merged with the theme classes of the slot. |
| `PageSizeSelect` | The select of the page size picker. Classes given here are merged with the theme classes of the slot. |
| `PageSizeForm` | The form around the page size picker in a statically rendered list. Classes given here are merged with the theme classes of the slot. |
| `Error` | The error state shown when a load failed. Classes given here are merged with the theme classes of the slot. |
| `Filters` | The container of the filter tags and of the add and clear buttons. Classes given here are merged with the theme classes of the slot. |
| `FilterTags` | The list of filter tags. Classes given here are merged with the theme classes of the slot. |
| `FilterTag` | One filter tag. Classes given here are merged with the theme classes of the slot. |
| `FilterTagButton` | The button of a filter tag that opens its editor. Classes given here are merged with the theme classes of the slot. |
| `FilterTagLabel` | The name of the filter inside a tag. Classes given here are merged with the theme classes of the slot. |
| `FilterTagOperator` | The operator text inside a tag. Classes given here are merged with the theme classes of the slot. |
| `FilterTagValue` | The value text inside a tag. Classes given here are merged with the theme classes of the slot. |
| `FilterTagRemove` | The button that removes a filter from its tag. Classes given here are merged with the theme classes of the slot. |
| `FilterTagRemoveIcon` | The icon of the remove button of a tag. Classes given here are merged with the theme classes of the slot. |
| `AddFilter` | The add filter button of KlyDataListAddFilter`1 . Classes given here are merged with the theme classes of the slot. |
| `ClearFilters` | The clear filters button of KlyDataListClearFilters`1 . Classes given here are merged with the theme classes of the slot. |
| `FilterPopover` | The popover that holds a filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterEditor` | The root of KlyDataListFilterEditor`1 . Classes given here are merged with the theme classes of the slot. |
| `FilterEditorTitle` | The name of the filter above its editor. Classes given here are merged with the theme classes of the slot. |
| `FilterField` | A labelled field inside a filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterFieldLabel` | The label of a field inside a filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterOperator` | The operator select of a filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterInput` | The value input of a filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterOptions` | The list of options of an option filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterOption` | One option of an option filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterOptionLink` | The link of an option in a statically rendered editor. Classes given here are merged with the theme classes of the slot. |
| `FilterOptionCount` | The count shown next to an option when its filter has facets. Classes given here are merged with the theme classes of the slot. |
| `FilterOptionCheck` | The checkbox of an option. Classes given here are merged with the theme classes of the slot. |
| `FilterEmpty` | The text shown when an option filter has no options. Classes given here are merged with the theme classes of the slot. |
| `FilterActions` | The row of Apply, Cancel and Reset buttons of an editor. Classes given here are merged with the theme classes of the slot. |
| `FilterChoices` | The group of operator choices of an editor. Classes given here are merged with the theme classes of the slot. |
| `FilterMenu` | The menu that lists the filters in KlyDataListAddFilter`1 . Classes given here are merged with the theme classes of the slot. |
| `FilterMenuItem` | One entry of the add filter menu. Classes given here are merged with the theme classes of the slot. |
| `FilterMenuHeader` | The header of the add filter menu. Classes given here are merged with the theme classes of the slot. |
| `FilterBack` | The button that goes back from an editor to the add filter menu. Classes given here are merged with the theme classes of the slot. |
| `FilterSection` | A section of an editor. Classes given here are merged with the theme classes of the slot. |
| `FilterRange` | The container of the inputs of a range filter. Classes given here are merged with the theme classes of the slot. |
| `FilterRangeSlider` | The slider of a number range filter. Classes given here are merged with the theme classes of the slot. |
| `FilterPresets` | The group of preset buttons of a date filter editor. Classes given here are merged with the theme classes of the slot. |
| `FilterHint` | The line that reads back the range of a filter. Classes given here are merged with the theme classes of the slot. |
| `FilterPopoverWide` | Added to the popover of an editor that needs more room. Classes given here are merged with the theme classes of the slot. |
| `FilterPanel` | The root of KlyDataListFilterPanel`1 . Classes given here are merged with the theme classes of the slot. |
| `FilterPanelHeader` | The header of the filter panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelTitle` | The title of the filter panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelCount` | The count of active filters in the header of the panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelDescription` | The line under the title of the filter panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelSection` | One collapsible section of the filter panel, one per filter. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelTrigger` | The button that opens or closes a section of the panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelContent` | The content of a section of the panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelEditor` | The editor inside a section of the panel. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelFooter` | The footer of the panel that holds the Apply and Reset buttons. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelEmpty` | The text shown when the schema has no filters. Classes given here are merged with the theme classes of the slot. |
| `FilterNativeInput` | A native input of the statically rendered filter forms. Classes given here are merged with the theme classes of the slot. |
| `FilterNativeLabel` | The label of a native input of the statically rendered filter forms. Classes given here are merged with the theme classes of the slot. |
| `FilterPanelResults` | The live region that announces the number of results. Classes given here are merged with the theme classes of the slot. |
| `SelectCell` | The cell of the selection checkbox column, header and body. Classes given here are merged with the theme classes of the slot. |
| `RowSelected` | Added to a row while it is ticked. Classes given here are merged with the theme classes of the slot. |
| `SelectionActions` | The root of KlyDataListSelectionActions`1 . Classes given here are merged with the theme classes of the slot. |
| `SelectionBar` | The bar that shows the selection count and the bulk actions. Classes given here are merged with the theme classes of the slot. |
| `SelectionCount` | The text that gives the number of selected rows. Classes given here are merged with the theme classes of the slot. |
| `SelectionLive` | The live region that announces the selection to assistive technologies. Classes given here are merged with the theme classes of the slot. |
| `SelectionScope` | The buttons that switch between the ticked rows and every result. Classes given here are merged with the theme classes of the slot. |
| `SelectionGroup` | The group of action buttons in the selection bar. Classes given here are merged with the theme classes of the slot. |
| `ActionsDropdown` | The trigger button of KlyDataListActionsDropdown`1 . Classes given here are merged with the theme classes of the slot. |
| `RowActionsCell` | The cell of the row actions column, header and body. Classes given here are merged with the theme classes of the slot. |
| `RowActions` | The root of KlyDataListRowActions`1 . Classes given here are merged with the theme classes of the slot. |
| `RowActionsInline` | The inline buttons of the row actions. Classes given here are merged with the theme classes of the slot. |
| `RowActionsMenu` | The menu of the row actions that do not fit inline. Classes given here are merged with the theme classes of the slot. |
| `RowActionsPhone` | The single button that opens the row actions sheet on a phone. Classes given here are merged with the theme classes of the slot. |
| `SheetList` | The list of actions inside the phone sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetDivider` | The divider between groups of actions in the sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetEntry` | One entry of the sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetHeading` | The heading of a submenu in the sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetItem` | The button or link of an action in the sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetReason` | The text that says why an action is disabled, in the sheet. Classes given here are merged with the theme classes of the slot. |
| `SheetIcon` | The icon of an action in the sheet. Classes given here are merged with the theme classes of the slot. |
| `InfiniteLoader` | The root of KlyDataListInfiniteLoader`1 . Classes given here are merged with the theme classes of the slot. |
| `LoadMoreError` | The block shown when loading the next page failed. Classes given here are merged with the theme classes of the slot. |
| `LoadMoreErrorText` | The message inside that block. Classes given here are merged with the theme classes of the slot. |
| `CursorReset` | The button that goes back to the first rows when a cursor in the address matches nothing. Classes given here are merged with the theme classes of the slot. |
| `CursorPrevious` | The button that shows the page before the rows on screen, in a list with BackwardPaging . Classes given here are merged with the theme classes of the slot. |
| `InfiniteEnd` | The text shown after the last page has loaded. Classes given here are merged with the theme classes of the slot. |
| `InfiniteStatus` | The live region of the Load more button. Classes given here are merged with the theme classes of the slot. |
| `FilterRow` | The row of filter fields under the header ( FilterRow ), added to the classes of tr . Classes given here are merged with the theme classes of the slot. |
| `FilterRowCell` | A cell of the filter row, added to the classes of th . Classes given here are merged with the theme classes of the slot. |
| `FilterRowField` | The field and the clear button of a cell of the filter row. Classes given here are merged with the theme classes of the slot. |
| `FilterRowClear` | The button that takes the filter of a column off in the filter row. Classes given here are merged with the theme classes of the slot. |
| `FilterRowClearIcon` | The icon of the clear button of the filter row. Classes given here are merged with the theme classes of the slot. |
| `CellEditor` | The editor of a cell being edited ( EditMode ) and its message. Classes given here are merged with the theme classes of the slot. |
| `CellEditError` | The message of a refused value under a cell editor. Classes given here are merged with the theme classes of the slot. |
| `RowEditActions` | The Save and Cancel buttons of a row being edited ( Row ). Classes given here are merged with the theme classes of the slot. |
| `ThGroup` | The header cell of a column group ( KlyDataListColumnGroup`1 ), added to the classes of th . Classes given here are merged with the theme classes of the slot. |
| `ThPinnedStart` | Added to a header cell pinned to the start edge. Classes given here are merged with the theme classes of the slot. |
| `ThPinnedEnd` | Added to a header cell pinned to the end edge. Classes given here are merged with the theme classes of the slot. |
| `TdPinnedStart` | Added to a body cell pinned to the start edge. Classes given here are merged with the theme classes of the slot. |
| `TdPinnedEnd` | Added to a body cell pinned to the end edge. Classes given here are merged with the theme classes of the slot. |
| `ColResize` | The resize handle at the end edge of a header cell. Classes given here are merged with the theme classes of the slot. |
| `ColumnsPanel` | The root of KlyDataListColumnPanel`1 . Classes given here are merged with the theme classes of the slot. |
| `ColumnsPopover` | The popover of the columns panel. Classes given here are merged with the theme classes of the slot. |
| `ColumnsContent` | The content of the columns popover. Classes given here are merged with the theme classes of the slot. |
| `ColumnsHeader` | The header of the columns popover. Classes given here are merged with the theme classes of the slot. |
| `ColumnsTitle` | The title of the columns popover. Classes given here are merged with the theme classes of the slot. |
| `ColumnsCount` | The count of visible columns in the header of the popover. Classes given here are merged with the theme classes of the slot. |
| `ColumnsList` | The list of columns. Classes given here are merged with the theme classes of the slot. |
| `ColumnsItem` | One column of the list. Classes given here are merged with the theme classes of the slot. |
| `ColumnsLabel` | The label of a column, with its checkbox. Classes given here are merged with the theme classes of the slot. |
| `ColumnsActions` | The pin and move controls of a column. Classes given here are merged with the theme classes of the slot. |
| `ColumnsIconBtn` | An icon button of the panel. Classes given here are merged with the theme classes of the slot. |
| `ColumnsIconBtnActive` | Added to an icon button that is on, such as a pinned column. Classes given here are merged with the theme classes of the slot. |
| `ColSized` | Added to the cells of a column that has a fixed width. Classes given here are merged with the theme classes of the slot. |
| `ColumnsAll` | The row with the show all and reset buttons. Classes given here are merged with the theme classes of the slot. |
| `ColumnsHint` | The hint that says one column must stay visible. Classes given here are merged with the theme classes of the slot. |
| `ColumnsGrip` | The drag grip of a column. Classes given here are merged with the theme classes of the slot. |
| `ColumnsLive` | The live region that announces column changes. Classes given here are merged with the theme classes of the slot. |
| `ColumnsPinGroup` | The group of pin buttons of a column. Classes given here are merged with the theme classes of the slot. |
| `ColumnsSearch` | The search field of the panel. Classes given here are merged with the theme classes of the slot. |
| `SortMenu` | The trigger button of KlyDataListSortMenu`1 . Classes given here are merged with the theme classes of the slot. |
| `SortMenuPopover` | The popover of the sort menu. Classes given here are merged with the theme classes of the slot. |
| `SortMenuContent` | The content of the sort popover. Classes given here are merged with the theme classes of the slot. |
| `SortMenuHeader` | The header of the sort popover. Classes given here are merged with the theme classes of the slot. |
| `SortMenuTitle` | The title of the sort popover. Classes given here are merged with the theme classes of the slot. |
| `SortMenuDirections` | The group of the ascending and descending buttons. Classes given here are merged with the theme classes of the slot. |
| `SortMenuDirection` | One direction button. Classes given here are merged with the theme classes of the slot. |
| `SortMenuList` | The list of sortable fields. Classes given here are merged with the theme classes of the slot. |
| `SortMenuItem` | One sortable field of the list. Classes given here are merged with the theme classes of the slot. |
| `LayoutSwitch` | The root of KlyDataListLayoutSwitch`1 . Classes given here are merged with the theme classes of the slot. |
| `LayoutOption` | One button of the layout switch. Classes given here are merged with the theme classes of the slot. |
| `GridRoot` | The root of KlyDataListGrid`1 . Classes given here are merged with the theme classes of the slot. |
| `GridHeader` | The header row of the grid that holds the select all box. Classes given here are merged with the theme classes of the slot. |
| `Grid` | The container of the cards. Classes given here are merged with the theme classes of the slot. |
| `GridCard` | One card. Classes given here are merged with the theme classes of the slot. |
| `GridCardTop` | The top of a card: selection box and row actions. Classes given here are merged with the theme classes of the slot. |
| `GridCardBody` | The body of a card. Classes given here are merged with the theme classes of the slot. |
| `GridCardFields` | The list of fields of a card. Classes given here are merged with the theme classes of the slot. |
| `GridCardField` | One field of a card. Classes given here are merged with the theme classes of the slot. |
| `GridCardFieldLabel` | The label of a field of a card. Classes given here are merged with the theme classes of the slot. |
| `GridCardFieldValue` | The value of a field of a card. Classes given here are merged with the theme classes of the slot. |
| `GridEmpty` | The container of the empty state of the grid. Classes given here are merged with the theme classes of the slot. |
| `ViewToggle` | The button of KlyDataListViewToggle`1 . Classes given here are merged with the theme classes of the slot. |
| `SummaryHeader` | The header of the summary row list that holds the select all box. Classes given here are merged with the theme classes of the slot. |
| `SummaryList` | The list of summary rows. Classes given here are merged with the theme classes of the slot. |
| `SummaryRow` | One summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryLeading` | The leading content of a summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryBody` | The text block of a summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryTitle` | The title of a summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryTitleLink` | The title of a summary row when it is a link. Classes given here are merged with the theme classes of the slot. |
| `SummaryTitleButton` | The title of a summary row when it is a button. Classes given here are merged with the theme classes of the slot. |
| `SummaryMeta` | The second line of a summary row: status and details. Classes given here are merged with the theme classes of the slot. |
| `SummaryStatus` | The status content of a summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryDetails` | The details text of a summary row. Classes given here are merged with the theme classes of the slot. |
| `SummaryActions` | The row actions of a summary row. Classes given here are merged with the theme classes of the slot. |
| `GroupRow` | The group header row of the table. Classes given here are merged with the theme classes of the slot. |
| `GroupCell` | The cell of a group header row. Classes given here are merged with the theme classes of the slot. |
| `SummaryGroupRow` | The group header in the summary row list. Classes given here are merged with the theme classes of the slot. |
| `GridGroup` | The container of one group of cards. Classes given here are merged with the theme classes of the slot. |
| `GridGroupHeader` | The header of one group of cards. Classes given here are merged with the theme classes of the slot. |
| `GroupHeader` | The root of KlyDataListGroupHeader`1 . Classes given here are merged with the theme classes of the slot. |
| `GroupToggle` | The fold button of a group header. Classes given here are merged with the theme classes of the slot. |
| `GroupChevron` | The chevron of the fold button. Classes given here are merged with the theme classes of the slot. |
| `GroupChevronExpanded` | Added to the chevron while the group is open. Classes given here are merged with the theme classes of the slot. |
| `GroupLabel` | The label of a group. Classes given here are merged with the theme classes of the slot. |
| `GroupSummary` | The summary badge beside the label of a group. Classes given here are merged with the theme classes of the slot. |
| `TreeCell` | The cell that holds the tree rails, the toggle and the content. Classes given here are merged with the theme classes of the slot. |
| `TreeRailBlank` | A rail segment with no line. Classes given here are merged with the theme classes of the slot. |
| `TreeRailPass` | A rail segment with a vertical line that continues to the next sibling of an ancestor. Classes given here are merged with the theme classes of the slot. |
| `TreeRailBranch` | A rail segment with a branch to a node that has later siblings. Classes given here are merged with the theme classes of the slot. |
| `TreeRailLast` | A rail segment with a branch to the last node of its level. Classes given here are merged with the theme classes of the slot. |
| `TreeToggle` | The expand and collapse button of a branch node. Classes given here are merged with the theme classes of the slot. |
| `TreeChevron` | The chevron of the toggle. Classes given here are merged with the theme classes of the slot. |
| `TreeChevronExpanded` | Added to the chevron while the node is open. Classes given here are merged with the theme classes of the slot. |
| `TreeSpacer` | The spacer that takes the place of the toggle on a leaf node. Classes given here are merged with the theme classes of the slot. |
| `TreeContent` | The cell content next to the toggle. Classes given here are merged with the theme classes of the slot. |
| `Tfoot` | The table footer section that holds the summary rows. Classes given here are merged with the theme classes of the slot. |
| `TfootRow` | A summary row of the footer. Classes given here are merged with the theme classes of the slot. |
| `TfootCell` | A cell of a summary row. Classes given here are merged with the theme classes of the slot. |
| `TfootCellPinnedStart` | Added to a footer cell pinned to the start edge. Classes given here are merged with the theme classes of the slot. |
| `TfootCellPinnedEnd` | Added to a footer cell pinned to the end edge. Classes given here are merged with the theme classes of the slot. |
| `TfootLabel` | The label of a summary row. Classes given here are merged with the theme classes of the slot. |
| `ProgressLine` | The progress indicator drawn at the top of the table while rows reload. Classes given here are merged with the theme classes of the slot. |
| `ProgressLineBar` | The moving bar inside the progress indicator. Classes given here are merged with the theme classes of the slot. |
| `HeaderCell` | The content wrapper of a header cell. Classes given here are merged with the theme classes of the slot. |
| `HeaderMenu` | The wrapper of the header menu of a column. Classes given here are merged with the theme classes of the slot. |
| `HeaderMenuTrigger` | The button that opens the header menu of a column. Classes given here are merged with the theme classes of the slot. |
