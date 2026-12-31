# DataListColumns

The column panel of a data list: show or hide columns, show or hide them all, reorder by dragging or with buttons, pin to either edge, resize by pointer or keyboard, and remember it all in a cookie that the server reads at the first paint.

## Examples

### Column panel, pinning, resize and cookie persistence

KlyDataListColumnPanel opens a popover that lists the columns that are not Required, each with a visibility box, a grip to drag it, Move up and Move down buttons (the keyboard way to reorder: the grip is a pointer shortcut), and Pin to start and Pin to end toggles. Show all, Hide all and Reset columns sit above the list, and a search field appears from SearchThreshold columns (30 by default). The last visible column cannot be hidden, and every change is said in a polite live region. A Required column, the selection column and the row actions column are not in the panel and never move or hide. KlyDataListTable Resizable=true puts a handle on the end edge of each header: drag it, or focus it and press ArrowLeft and ArrowRight (16 px, 64 with Shift; in right-to-left text the arrow that points away from the start grows), Home and End for the limits (MinWidth and MaxWidth of the column, 64 and 900 px by default) and Delete for the declared width. A width keeps its column at that size whatever its content (a longer text is cut with an ellipsis). A column with Pinned (or pinned in the panel) sticks to its edge from the sm breakpoint up, after the selection column and before the row actions column; a pinned column without a width gets 150 px, and below sm pinned columns scroll with the table and the panel leaves the pin buttons out. PreferencesKey of KlyDataList keeps visibility, order, pins and widths in the grouped cookie klyroo-dl-cols (the other Klyroo.UI cookies' rule: the slug of the path base in the name below a base, that path, SameSite=Lax, Secure on https, a year, up to 3,000 characters across up to 32 lists in LRU order and 600 characters per list, only the keys of the list's columns, widths clamped to the limits of the column); in a Blazor Hybrid web view (MAUI), where no server reads cookies, the same grouped value is kept in localStorage. A static render and a prerender read the cookie through AddKlyrooServer() of Klyroo.UI.Server (which marks the response Cache-Control: private and Vary: Cookie), so hidden columns, the order, the pins and the widths are in the first HTML with no layout to correct, and a prerender hands the value to the interactive render in the persistent state (a few dozen bytes, counted in the page budget). Statically rendered there is no panel and no handle: the page applies the cookie but cannot change it. The columns are never part of the URL.

```razor demo="DataListColumnsExample"
@using Klyroo.Query

@* The column panel, resizing and pinning of a data list, remembered in a cookie (PreferencesKey): the first list has the plain case, the second one a selection column and row actions, which stay where they are.
   Columns are never in the URL. Statically rendered, the page applies the cookie (hidden columns, order, pins, widths) at its first paint; the panel and the resize handles need the page to be interactive. *@
<div class="flex w-full flex-col gap-8">
    <div class="w-full" data-testid="list-columns">
        <KlyDataList TItem="Invoice" Label="Invoices with configurable columns" Schema="InvoiceData.Schema" Items="_items" UrlKey="cols" PreferencesKey="demo-cols">
            <div class="flex flex-wrap items-center justify-between gap-2">
                <KlyDataListSearch />
                <div class="flex items-center gap-2">
                    <KlyDataListResultCount />
                    <KlyDataListColumnPanel SearchThreshold="3" />
                    <KlyDataListRefresh />
                </div>
            </div>
            <KlyDataListTable Caption="Invoices with configurable columns" Resizable="true">
                <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" Width="90" Pinned="DataListPin.Start" />
                <KlyDataListFieldColumn Field="customer" Required="true" Width="220" />
                <KlyDataListFieldColumn Field="status" Width="140" />
                <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" Width="150" />
                <KlyDataListFieldColumn Field="issued" Title="Issued date" Width="160" />
            </KlyDataListTable>
            <KlyDataListPagination />
        </KlyDataList>
    </div>

    <div class="w-full" data-testid="list-columns-fixed">
        <KlyDataList TItem="Invoice" Label="Invoices with selection and row actions" Schema="InvoiceData.Schema" Items="_items" UrlKey="fixed" PreferencesKey="demo-cols-fixed" Selectable="true">
            <div class="flex flex-wrap items-center justify-end gap-2">
                <KlyDataListColumnPanel />
            </div>
            <KlyDataListTable Caption="Invoices with selection and row actions" Resizable="true" RowActions="_actions" RowActionsMaxVisible="1">
                <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" Width="90" />
                <KlyDataListFieldColumn Field="customer" Width="220" />
                <KlyDataListFieldColumn Field="status" Width="140" />
                <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" Width="150" />
            </KlyDataListTable>
            <KlyDataListPagination />
        </KlyDataList>
    </div>
</div>

@code {
    private static readonly Invoice[] _items = InvoiceData.All[..25];

    private static readonly DataListRowAction<Invoice>[] _actions =
    [
        new() { Key = "open", Label = "Open", Icon = "download", Href = c => $"#invoice-{c.Item.Id}" },
    ];
}
```

## API

### `KlyDataListColumnPanel<TItem>`

A button that opens a popover to show and hide columns, reorder them, pin them to either edge and restore the defaults. Changes are kept in the column preferences of the list ( PreferencesKey ).

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `AllowPinning` | `bool` | `true` | Shows Pin to start / Pin to end controls (true by default). |
| `AllowReorder` | `bool` | `true` | Shows the drag grip and the Move up / Move down buttons to reorder columns (true by default). |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Label` | `string` |  | Label of the trigger button and heading of the popover. Defaults to the localized "Columns". |
| `SearchThreshold` | `int` | `30` | Shows a search box inside the panel when at least this many configurable columns exist (30 by default; 0 always shows it; a negative number never). |
| `Size` | `KlySize` | `KlySize.Sm` | Size of the trigger button (small by default). Values: `Xs`, `Sm`, `Md`, `Lg`, `Xl`. |
| `Ui` | `DataListUi` |  | Per-instance classes for each slot. |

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
