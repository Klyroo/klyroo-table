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

`Ui` takes a `DataListUi` with one class string per slot, merged after the theme. A name with a dot is a slot of a group: `new DataListUi { Toolbar = new() { Root = "..." } }`.

| Slot | Styles |
| :--- | :--- |
| `Root` | The outer element of the list. |
| `Toolbar.Root` | The row that holds the search field, the result count and the refresh button in the default layout. |
| `Toolbar.Search` | The search form of KlyDataListSearch`1 . |
| `Toolbar.SearchField` | The wrapper around the search input and its clear button. |
| `Toolbar.SearchInput` | The search input. |
| `Toolbar.SearchClear` | The button that clears the search text. |
| `Toolbar.SearchClearIcon` | The icon of the clear button of the search field. |
| `Toolbar.SearchSubmit` | The submit button of the search form, shown in a statically rendered list. |
| `Toolbar.ResultCount` | The text that gives the number of results. |
| `Toolbar.Refresh` | The refresh button of KlyDataListRefresh`1 . |
| `Toolbar.RefreshIcon` | The icon of the refresh button. |
| `Toolbar.RefreshIconBusy` | The icon of the refresh button while the rows load again. |
| `Toolbar.Export` | The container of the button of KlyDataListExport`1 . |
| `Toolbar.ExportMessage` | The message that says why an export was refused or failed. |
| `Toolbar.LayoutSwitch` | The root of KlyDataListLayoutSwitch`1 . |
| `Toolbar.LayoutOption` | One button of the layout switch. |
| `Toolbar.ViewToggle` | The button of KlyDataListViewToggle`1 . |
| `Toolbar.ActionsDropdown` | The trigger button of KlyDataListActionsDropdown`1 . |
| `Table.Root` | The scrolling region around the table. |
| `Table.Table` | The table element. |
| `Table.Caption` | The visually hidden caption of the table. |
| `Table.Body` | The table body. |
| `Table.Row` | A table row. |
| `Table.RowSelected` | Added to a row while it is ticked. |
| `Table.RowClickable` | Added to a row that runs OnRowClick . |
| `Table.RowLinked` | Added to a row that is a link ( RowHref ). |
| `Table.RowLink` | The link that covers a row with a RowHref . |
| `Table.Cell` | A body cell. |
| `Table.CellStart` | Added to a body cell whose content is aligned to the start. |
| `Table.CellCenter` | Added to a body cell whose content is centered. |
| `Table.CellEnd` | Added to a body cell whose content is aligned to the end. |
| `Table.CellPinnedStart` | Added to a body cell pinned to the start edge. |
| `Table.CellPinnedEnd` | Added to a body cell pinned to the end edge. |
| `Table.CellSized` | Added to the cells of a column that has a fixed width. |
| `Table.Empty` | The cell that holds the empty state of the table. |
| `Table.Skeleton` | A placeholder bar shown in a cell while the first rows load. |
| `Table.Error` | The error state shown when a load failed. |
| `Table.ProgressLine` | The progress indicator drawn at the top of the table while rows reload. |
| `Table.ProgressLineBar` | The moving bar inside the progress indicator. |
| `Header.Root` | The table header section. |
| `Header.Cell` | A header cell. |
| `Header.CellStart` | Added to a header cell whose text is aligned to the start. |
| `Header.CellCenter` | Added to a header cell whose text is centered. |
| `Header.CellEnd` | Added to a header cell whose text is aligned to the end. |
| `Header.CellPinnedStart` | Added to a header cell pinned to the start edge. |
| `Header.CellPinnedEnd` | Added to a header cell pinned to the end edge. |
| `Header.GroupCell` | The header cell of a column group ( KlyDataListColumnGroup`1 ), added to the classes of th . |
| `Header.Content` | The content wrapper of a header cell. |
| `Header.Menu` | The wrapper of the header menu of a column. |
| `Header.MenuTrigger` | The button that opens the header menu of a column. |
| `Header.SortButton` | The button of a header cell that sorts by its column. |
| `Header.SortIcon` | The sort direction icon of a header cell. |
| `Header.SortIconActive` | The sort direction icon of the header cell the rows are sorted by. |
| `Header.ResizeHandle` | The resize handle at the end edge of a header cell. |
| `FilterRow.Root` | The row of filter fields under the header ( FilterRow ), added to the classes of tr . |
| `FilterRow.Cell` | A cell of the filter row, added to the classes of th . |
| `FilterRow.Field` | The field and the clear button of a cell of the filter row. |
| `FilterRow.Clear` | The button that takes the filter of a column off in the filter row. |
| `FilterRow.ClearIcon` | The icon of the clear button of the filter row. |
| `Footer.Root` | The table footer section that holds the summary rows. |
| `Footer.Row` | A summary row of the footer. |
| `Footer.Cell` | A cell of a summary row. |
| `Footer.CellPinnedStart` | Added to a footer cell pinned to the start edge. |
| `Footer.CellPinnedEnd` | Added to a footer cell pinned to the end edge. |
| `Footer.Label` | The label of a summary row. |
| `Groups.Row` | The group header row of the table. |
| `Groups.Cell` | The cell of a group header row. |
| `Groups.Header` | The root of KlyDataListGroupHeader`1 . |
| `Groups.Toggle` | The fold button of a group header. |
| `Groups.Chevron` | The chevron of the fold button. |
| `Groups.ChevronExpanded` | Added to the chevron while the group is open. |
| `Groups.Label` | The label of a group. |
| `Groups.Summary` | The summary badge beside the label of a group. |
| `Tree.Cell` | The cell that holds the tree rails, the toggle and the content. |
| `Tree.RailBlank` | A rail segment with no line. |
| `Tree.RailPass` | A rail segment with a vertical line that continues to the next sibling of an ancestor. |
| `Tree.RailBranch` | A rail segment with a branch to a node that has later siblings. |
| `Tree.RailLast` | A rail segment with a branch to the last node of its level. |
| `Tree.Toggle` | The expand and collapse button of a branch node. |
| `Tree.Chevron` | The chevron of the toggle. |
| `Tree.ChevronExpanded` | Added to the chevron while the node is open. |
| `Tree.LoadingIcon` | The icon that takes the place of the chevron while the children of a node load. |
| `Tree.Spacer` | The spacer that takes the place of the toggle on a leaf node. |
| `Tree.Content` | The cell content next to the toggle. |
| `Tree.StatusRow` | The row under an expanded node that says its children load, could not be loaded or do not exist. |
| `Tree.StatusCell` | The cell of that row. |
| `Tree.Status` | The text shown while the children of a node load, or when it has none. |
| `Tree.Error` | The block shown when the children of a node could not be loaded. |
| `Tree.ErrorText` | The message inside that block. |
| `Detail.Row` | The full-width row under an open row. |
| `Detail.Cell` | The cell of that row, which holds the template. |
| `Detail.Toggle` | The button that opens and closes the detail row. |
| `Editing.Editor` | The editor of a cell being edited and its message. |
| `Editing.Error` | The message of a refused value under a cell editor. |
| `Editing.RowActions` | The Save and Cancel buttons of a row being edited ( Row ). |
| `Grid.Root` | The root of KlyDataListGrid`1 . |
| `Grid.Header` | The header row of the grid that holds the select all box. |
| `Grid.Cards` | The container of the cards. |
| `Grid.Card` | One card. |
| `Grid.CardTop` | The top of a card: selection box and row actions. |
| `Grid.CardBody` | The body of a card. |
| `Grid.CardFields` | The list of fields of a card. |
| `Grid.CardField` | One field of a card. |
| `Grid.CardFieldLabel` | The label of a field of a card. |
| `Grid.CardFieldValue` | The value of a field of a card. |
| `Grid.Group` | The container of one group of cards. |
| `Grid.GroupHeader` | The header of one group of cards. |
| `Grid.Empty` | The container of the empty state of the grid. |
| `RowSummary.Header` | The header of the summary row list that holds the select all box. |
| `RowSummary.List` | The list of summary rows. |
| `RowSummary.Row` | One summary row. |
| `RowSummary.GroupRow` | The group header in the summary row list. |
| `RowSummary.Leading` | The leading content of a summary row. |
| `RowSummary.Body` | The text block of a summary row. |
| `RowSummary.Title` | The title of a summary row. |
| `RowSummary.TitleLink` | The title of a summary row when it is a link. |
| `RowSummary.TitleButton` | The title of a summary row when it is a button. |
| `RowSummary.Meta` | The second line of a summary row: status and details. |
| `RowSummary.Status` | The status content of a summary row. |
| `RowSummary.Details` | The details text of a summary row. |
| `RowSummary.Actions` | The row actions of a summary row. |
| `Pagination.Root` | The container of KlyDataListPagination`1 . |
| `Pagination.PageSize` | The page size picker with its label. |
| `Pagination.PageSizeLabel` | The label of the page size picker. |
| `Pagination.PageSizeSelect` | The select of the page size picker. |
| `Pagination.PageSizeForm` | The form around the page size picker in a statically rendered list. |
| `InfiniteLoader.Root` | The root of KlyDataListInfiniteLoader`1 . |
| `InfiniteLoader.Status` | The live region of the Load more button. |
| `InfiniteLoader.End` | The text shown after the last page has loaded. |
| `InfiniteLoader.Previous` | The button that shows the page before the rows on screen, in a list with BackwardPaging . |
| `InfiniteLoader.Reset` | The button that goes back to the first rows when a cursor in the address matches nothing. |
| `InfiniteLoader.Error` | The block shown when loading the next page failed. |
| `InfiniteLoader.ErrorText` | The message inside that block. |
| `Filters.Root` | The container of the filter tags and of the add and clear buttons. |
| `Filters.Tags` | The list of filter tags. |
| `Filters.Tag` | One filter tag. |
| `Filters.TagButton` | The button of a filter tag that opens its editor. |
| `Filters.TagLabel` | The name of the filter inside a tag. |
| `Filters.TagOperator` | The operator text inside a tag. |
| `Filters.TagValue` | The value text inside a tag. |
| `Filters.TagRemove` | The button that removes a filter from its tag. |
| `Filters.TagRemoveIcon` | The icon of the remove button of a tag. |
| `Filters.Add` | The add filter button of KlyDataListAddFilter`1 . |
| `Filters.Clear` | The clear filters button of KlyDataListClearFilters`1 . |
| `Filters.Menu` | The menu that lists the filters in KlyDataListAddFilter`1 . |
| `Filters.MenuHeader` | The header of the add filter menu. |
| `Filters.MenuItem` | One entry of the add filter menu. |
| `Filters.Back` | The button that goes back from an editor to the add filter menu. |
| `Filters.Popover` | The popover that holds a filter editor. |
| `Filters.PopoverWide` | Added to the popover of an editor that needs more room. |
| `FilterEditor.Root` | The root of KlyDataListFilterEditor`1 . |
| `FilterEditor.Title` | The name of the filter above its editor. |
| `FilterEditor.Section` | A section of an editor. |
| `FilterEditor.Field` | A labelled field inside a filter editor. |
| `FilterEditor.FieldLabel` | The label of a field inside a filter editor. |
| `FilterEditor.Operator` | The operator select of a filter editor. |
| `FilterEditor.Choices` | The group of operator choices of an editor. |
| `FilterEditor.Input` | The value input of a filter editor. |
| `FilterEditor.Range` | The container of the inputs of a range filter. |
| `FilterEditor.RangeSlider` | The slider of a number range filter. |
| `FilterEditor.Presets` | The group of preset buttons of a date filter editor. |
| `FilterEditor.Hint` | The line that reads back the range of a filter. |
| `FilterEditor.Options` | The list of options of an option filter editor. |
| `FilterEditor.Option` | One option of an option filter editor. |
| `FilterEditor.OptionLink` | The link of an option in a statically rendered editor. |
| `FilterEditor.OptionCheck` | The checkbox of an option. |
| `FilterEditor.OptionCount` | The count shown next to an option when its filter has facets. |
| `FilterEditor.Empty` | The text shown when an option filter has no options. |
| `FilterEditor.Actions` | The row of Apply, Cancel and Reset buttons of an editor. |
| `FilterEditor.NativeLabel` | The label of a native input of the statically rendered filter forms. |
| `FilterEditor.NativeInput` | A native input of the statically rendered filter forms. |
| `FilterPanel.Root` | The root of KlyDataListFilterPanel`1 . |
| `FilterPanel.Header` | The header of the filter panel. |
| `FilterPanel.Title` | The title of the filter panel. |
| `FilterPanel.Count` | The count of active filters in the header of the panel. |
| `FilterPanel.Description` | The line under the title of the filter panel. |
| `FilterPanel.Section` | One collapsible section of the filter panel, one per filter. |
| `FilterPanel.Trigger` | The button that opens or closes a section of the panel. |
| `FilterPanel.Content` | The content of a section of the panel. |
| `FilterPanel.Editor` | The editor inside a section of the panel. |
| `FilterPanel.Footer` | The footer of the panel that holds the Apply and Reset buttons. |
| `FilterPanel.Empty` | The text shown when the schema has no filters. |
| `FilterPanel.Results` | The live region that announces the number of results. |
| `Selection.Root` | The root of KlyDataListSelectionActions`1 . |
| `Selection.Bar` | The bar that shows the selection count and the bulk actions. |
| `Selection.Count` | The text that gives the number of selected rows. |
| `Selection.Live` | The live region that announces the selection to assistive technologies. |
| `Selection.Scope` | The buttons that switch between the ticked rows and every result. |
| `Selection.Group` | The group of action buttons in the selection bar. |
| `Selection.Cell` | The cell of the selection checkbox column, header and body. |
| `RowActions.Root` | The root of KlyDataListRowActions`1 . |
| `RowActions.Cell` | The cell of the row actions column, header and body. |
| `RowActions.Inline` | The inline buttons of the row actions. |
| `RowActions.Menu` | The menu of the row actions that do not fit inline. |
| `RowActions.Phone` | The single button that opens the row actions sheet on a phone. |
| `Sheet.List` | The list of actions inside the phone sheet. |
| `Sheet.Divider` | The divider between groups of actions in the sheet. |
| `Sheet.Entry` | One entry of the sheet. |
| `Sheet.Heading` | The heading of a submenu in the sheet. |
| `Sheet.Item` | The button or link of an action in the sheet. |
| `Sheet.Reason` | The text that says why an action is disabled, in the sheet. |
| `Sheet.Icon` | The icon of an action in the sheet. |
| `Columns.Root` | The root of KlyDataListColumnPanel`1 . |
| `Columns.Popover` | The popover of the columns panel. |
| `Columns.Content` | The content of the columns popover. |
| `Columns.Header` | The header of the columns popover. |
| `Columns.Title` | The title of the columns popover. |
| `Columns.Count` | The count of visible columns in the header of the popover. |
| `Columns.Search` | The search field of the panel. |
| `Columns.Hint` | The hint that says one column must stay visible. |
| `Columns.List` | The list of columns. |
| `Columns.Item` | One column of the list. |
| `Columns.Grip` | The drag grip of a column. |
| `Columns.Label` | The label of a column, with its checkbox. |
| `Columns.Actions` | The pin and move controls of a column. |
| `Columns.PinGroup` | The group of pin buttons of a column. |
| `Columns.IconButton` | An icon button of the panel. |
| `Columns.IconButtonActive` | Added to an icon button that is on, such as a pinned column. |
| `Columns.All` | The row with the show all and reset buttons. |
| `Columns.Live` | The live region that announces column changes. |
| `Sort.Root` | The trigger button of KlyDataListSortMenu`1 . |
| `Sort.Popover` | The popover of the sort menu. |
| `Sort.Content` | The content of the sort popover. |
| `Sort.Header` | The header of the sort popover. |
| `Sort.Title` | The title of the sort popover. |
| `Sort.Directions` | The group of the ascending and descending buttons. |
| `Sort.Direction` | One direction button. |
| `Sort.List` | The list of sortable fields. |
| `Sort.Item` | One sortable field of the list. |
| `Sort.Order` | The block of the sort menu that lists the fields the rows are sorted by, in order. |
| `Sort.OrderHeading` | The heading of that block. |
| `Sort.OrderList` | The list of the fields in order. |
| `Sort.OrderItem` | One field of the list. |
| `Sort.OrderIndex` | The rank of a field. |
| `Sort.OrderControls` | The buttons of a field: direction, move and remove. |
| `Sort.OrderButton` | One of those buttons. |
