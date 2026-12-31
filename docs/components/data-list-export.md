# DataListExport

Columns grouped under a shared header (KlyDataListColumnGroup), and the export of a list to a CSV file or an Excel workbook (KlyDataListExport) that keeps those groups as merged header rows.

## Examples

### Columns under a shared header

A KlyDataListColumnGroup draws a header cell over the columns placed in it, and groups nest: each level is one more header row. A group cell spans its columns with colspan and scope=colgroup, a column outside the groups spans the rows below with rowspan, and each body cell lists its headers (headers attribute), so a screen reader reads the groups before the column. The columns still sort, hide, move, pin and resize one by one, and a group split by a move is drawn over each run. With KeyboardNavigation=Grid, Home, End and the arrow keys walk the header by the columns on screen. A table without groups renders one header row, as before.

```razor demo="DataListColumnGroupsExample"
@using Klyroo.Query

@* Columns under a shared header: Delivery over City and Country, Amounts over Net and a nested Tax group. Each level of groups is one more header row, a group cell
   spans its columns (colspan, scope="colgroup"), a column outside the groups spans the rows below (rowspan), and every cell names its headers, so a screen reader
   reads "Amounts, Tax, Rate, 20%". The columns still sort one by one, and the arrow keys of KeyboardNavigation="Grid" walk the header by the columns on screen. *@
<div class="w-full" data-testid="list-column-groups">
    <KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders by delivery" UrlKey="grp">
        <KlyDataListTable Caption="Orders, with grouped columns" KeyboardNavigation="DataListKeyboardNavigation.Grid">
            <KlyDataListFieldColumn Field="customer" Title="Customer" />
            <KlyDataListColumnGroup Title="Delivery">
                <KlyDataListFieldColumn Field="city" Title="City" />
                <KlyDataListFieldColumn Field="country" Title="Country" />
            </KlyDataListColumnGroup>
            <KlyDataListColumnGroup Title="Amounts">
                <KlyDataListFieldColumn Field="net" Title="Net" Format="C0" Align="DataListAlign.End" />
                <KlyDataListColumnGroup Title="Tax">
                    <KlyDataListFieldColumn Field="rate" Title="Rate" Format="P0" Align="DataListAlign.End" />
                    <KlyDataListFieldColumn Field="tax" Title="Amount" Format="C0" Align="DataListAlign.End" />
                </KlyDataListColumnGroup>
            </KlyDataListColumnGroup>
        </KlyDataListTable>
    </KlyDataList>
</div>

@code {
    public sealed record Order(int Id, string Customer, string City, string Country, decimal Net, decimal Rate)
    {
        public decimal Tax => Math.Round(Net * Rate, 2);
    }

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.City, f => f.Sortable())
        .Field(o => o.Country, f => f.Sortable())
        .Field(o => o.Net, f => f.Sortable())
        .Field(o => o.Rate)
        .Field(o => o.Tax)
        .DefaultSort(o => o.Customer));

    private static readonly Order[] Orders =
    [
        new(1, "Café Lumière", "Lyon", "France", 1200m, 0.20m),
        new(2, "Kaffeehaus Morgen", "Hamburg", "Germany", 800m, 0.19m),
        new(3, "Caffè Aurora", "Turin", "Italy", 450m, 0.22m),
        new(4, "Tostadores del Sur", "Seville", "Spain", 975m, 0.21m),
    ];
}
```

### CSV and Excel files

KlyDataListExport writes the visible columns in their order, with the rows of this page or all results (and the selection while rows are ticked). Format=Xlsx writes an Excel workbook instead of a CSV file: numbers, dates and booleans stay typed, with the spreadsheet format of the Format of their column (C2, P0, d) in the culture of the page, text is stored as text and never run as a formula, the header is bold, frozen and has filter buttons, and a group of columns is a merged header row. The browser downloads the file through a stream; OnExport receives it instead (DataListExportResult.OpenRead) to save or upload it. A static render draws no button.

```razor demo="DataListExportExample"
@using Klyroo.Query

@* Two buttons write the same rows: CSV (the default) and an Excel workbook (Format="DataListExportFormat.Xlsx"). Each offers this page or all results.
   In the workbook the numbers, the dates and Paid stay typed, with the format of their column (C2, P0, d) in the culture of the page, the group Amounts is
   a merged header row over its columns, and the header is bold, frozen and has filter buttons. The browser downloads the file; a static page draws no button. *@
<div class="w-full" data-testid="list-export">
    <KlyDataList TItem="Order" Schema="Schema" Items="Orders" Label="Orders to export" UrlKey="xls">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListResultCount />
            <div class="flex items-center gap-2">
                <KlyDataListExport FileName="orders" Label="CSV" />
                <KlyDataListExport FileName="orders" Label="Excel" Format="DataListExportFormat.Xlsx" XlsxOptions="@(new DataListXlsxOptions { SheetName = "Orders" })" />
            </div>
        </div>
        <KlyDataListTable Caption="Orders to export">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" Width="80" />
            <KlyDataListFieldColumn Field="customer" Title="Customer" Width="220" />
            <KlyDataListColumnGroup Title="Amounts">
                <KlyDataListFieldColumn Field="net" Title="Net" Format="C2" Align="DataListAlign.End" />
                <KlyDataListFieldColumn Field="rate" Title="VAT" Format="P0" Align="DataListAlign.End" />
            </KlyDataListColumnGroup>
            <KlyDataListFieldColumn Field="placed" Title="Placed" Format="d" />
            <KlyDataListFieldColumn Field="paid" Title="Paid" />
        </KlyDataListTable>
        <KlyDataListPagination />
    </KlyDataList>
</div>

@code {
    public sealed record Order(int Id, string Customer, decimal Net, decimal Rate, DateOnly Placed, bool Paid);

    private static readonly DataListSchema<Order> Schema = DataListSchema.For<Order>(s => s
        .RowKey(o => o.Id)
        .Field(o => o.Id, f => f.Sortable())
        .Field(o => o.Customer, f => f.Sortable())
        .Field(o => o.Net, f => f.Sortable())
        .Field(o => o.Rate)
        .Field(o => o.Placed, f => f.Sortable())
        .Field(o => o.Paid)
        .DefaultSort(o => o.Id)
        .DefaultPageSize(10));

    private static readonly string[] Customers = ["Café Lumière", "Kaffeehaus Morgen", "Caffè Aurora", "Tostadores del Sur"];

    // 12 orders: the first page has 10, all results 12.
    private static readonly Order[] Orders =
    [
        .. Enumerable.Range(1, 12).Select(i => new Order(
            1000 + i,
            Customers[(i - 1) % Customers.Length],
            Math.Round(250m + i * 87.5m, 2),
            i % 2 == 0 ? 0.20m : 0.055m,
            new DateOnly(2026, 11, 1).AddDays(i * 2),
            i % 3 != 0)),
    ];
}
```

## API

### `KlyDataListExport<TItem>`

A button that exports the list as a CSV file: the visible columns in the order the user sees them, formatted like the table, with the culture of the page and a delimiter that fits it. With several sources of rows (this page, the selection, every result) it opens a menu. The file is downloaded by the browser, or handed to OnExport when the app saves it itself.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `CsvOptions` | `DataListCsvOptions` |  | How the file is written: delimiter, byte order mark, header, protection against formulas. Its culture defaults to the culture of the page, and the delimiter follows it ( ; where the decimal separator is a comma). |
| `FileName` | `string` |  | The name of the file, with or without .csv (or .xlsx ). Without it the label of the list, else export . |
| `Format` | `DataListExportFormat` | `DataListExportFormat.Csv` | The file the button writes: Csv (the default) or Xlsx , an Excel workbook where numbers, dates and booleans stay typed with the format of their column (see CancellationToken) ). Place two buttons to offer both. Values: `Csv`, `Xlsx`. |
| `Icon` | `string` | `"download"` | The name of the icon of the button ( download by default). |
| `Label` | `string` |  | The label of the button. Without it the localized "Export". |
| `LoadAll` | `Func<DataListRequest, CancellationToken, Task<IReadOnlyList<TItem>>>` |  | Loads every row a request matches, for All on a list over a provider or a queryable (the list never holds those rows). It receives the request without paging and facets, as the list sent it: send it to your server and apply it there with schema.Apply(query, request) . A list of rows in memory does not need it. |
| `MaxRows` | `int` | `100000` | The most rows one export may hold, whatever the scope (100,000 by default). A bigger export is refused before the rows are loaded when the source knows how many there are, with a message under the button (and OnError receives a DataListExportTooLargeException ): the file is built in memory on the server and sent to the browser, which a million rows would not survive. |
| `Scopes` | `IReadOnlyList<DataListExportScope>` |  | The sources of rows the user can pick from, in the order of the menu. By default this page, the selection and every result; each is offered only while it applies (the selection needs a ticked row, every result needs a list of rows in memory or LoadAll ). With one source left the button exports at once. |
| `Ui` | `DataListUi` |  | Per-instance classes for each slot. |
| `XlsxOptions` | `DataListXlsxOptions` |  | How an .xlsx workbook is written: sheet name, frozen header, filter buttons. Its culture defaults to the culture of the page. Only for Xlsx . |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnError` | `EventCallback<Exception>` | Raised when loading the rows or saving the file threw. Without a handler the failure is logged. |
| `OnExport` | `EventCallback<DataListExportResult>` | Raised with the finished file instead of the browser's download: save it yourself (a file picker in a MAUI app, an upload, a copy to the clipboard). Without a handler the browser downloads the file. |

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

### `KlyDataListColumnGroup<TItem>`

A header over several columns of a KlyDataListTable`1 : the columns placed inside it are drawn under one more header cell that spans them ( colspan , scope="colgroup" ). Groups nest, each level of groups is a header row, and a column outside any group (or in fewer levels) spans the rows above it ( rowspan ). Every body cell then names its column and its groups in its headers attribute, so a screen reader reads "Pay, Salary, 52 000". The columns of a group stay separate columns: they sort, hide, move, pin and resize one by one, and a group whose columns are split by a move or a pin is drawn in each run of adjacent columns. The groups are rows of the header in the .xlsx export too. A table without groups renders as before.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Align` | `DataListAlign` | `DataListAlign.Center` | Where the header cell places its content ( Center by default). Values: `Start`, `Center`, `End`. |
| `Class` | `string` |  | Classes added to the header cell of the group. |
| `Title` (required) | `string` | `""` | The text of the header cell over the columns of the group. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `HeaderTemplate` | `RenderFragment` | The content of the header cell, in place of Title (which still names the group in the export). |
| `ChildContent` | `RenderFragment` | The columns of the group, and groups nested in it. |
