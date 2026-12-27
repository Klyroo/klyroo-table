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
