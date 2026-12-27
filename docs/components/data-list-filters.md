# DataListFilters

Filters of a data list: filter tags with an editor in a popover, the Add filter menu, Clear filters, text, option, yes / no, number and date filters, in Live or Submit mode. Statically rendered the tags are links and the editors GET forms.

## Examples

### Filters

A schema whose fields have filters (text, option with declared options and counts, boolean) adds the filter tags, an Add filter menu and Clear filters to the default layout. A tag reads "Status is Paid, Pending +2": it opens the editor of the filter in a popover, and its x removes the filter (Remove filter Status). Text applies after a pause in the typing, options and Yes / No / Any at once; each applied change adds a history entry (flt.f.status=Paid,Pending) and goes back to page 1, so Back undoes one change, and the typing of one text stays in the entry its first pause made. Option counts leave out the filter's own selection. Statically rendered the tags, operators, options and choices are links and a text filter is a GET form; opening the popover needs the script of Klyroo.UI, no .NET. A filter that matches nothing offers Reset filters.

```razor demo="DataListFilterExample"
@* The default layout with filters: a schema whose fields have filters adds the tags, the add filter button and clear filters. Add a Customer filter and type a name, add a Status filter and tick
   options (the counts leave out the filter's own selection, so the other statuses stay visible), choose Yes or No for Reviewed, then Back: every applied change is a history entry (flt.f.*).
   Statically rendered the tags are links, the options and choices are links and the customer text is a GET form. *@
<div class="w-full" data-testid="list-filters">
    <KlyDataList TItem="Invoice" Label="Invoices with filters" Schema="InvoiceFilterData.Schema" Items="InvoiceData.All" UrlKey="flt" ResultJson="DemoJson.Default.DataListResultInvoice" />
</div>
```

### Filters, Submit mode

ApplyMode=Submit keeps the changes in the editor until Apply (one history entry); Cancel, Escape or a click outside drop them.

```razor demo="DataListFilterSubmitExample"
@* The same filters in the Submit apply mode: the editors keep their changes until Apply, Cancel or Escape drops them, and each Apply is one history entry (sub.f.*). The parts are placed by hand,
   so the filter row is the tags with the add filter button. *@
<div class="w-full space-y-3" data-testid="list-filters-submit">
    <KlyDataList TItem="Invoice" Label="Invoices with Submit filters" Schema="InvoiceFilterData.Schema" Items="InvoiceData.All" UrlKey="sub" ResultJson="DemoJson.Default.DataListResultInvoice">
        <KlyDataListFilterTags ShowAdd="true" ShowClear="true" ApplyMode="DataListApplyMode.Submit" />
        <KlyDataListResultCount />
        <KlyDataListTable Caption="Invoices with Submit filters">
            <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="customer" />
            <KlyDataListFieldColumn Field="status" />
            <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
        </KlyDataListTable>
        <KlyDataListPagination />
    </KlyDataList>
</div>
```

### Number filters

A number filter has the operators is, is not, is greater than, is at least, is less than, is at most and is between. The editor is a number field with the limits and the step of the filter (Number(0, 10, 700)) and, with WithNumberDisplay, a slider next to it; a range has a From and a To field and a slider with two ends, either end can stay empty, and changing the operator keeps the value (it becomes the start of a range). Numbers are read and written in the culture of the user, and WithNumberFormat sets the format of the tag (N2 here: "Amount is at least 100.00"). Each applied change is a history entry and goes back to page 1 (num.f.amount.gte=100). Statically rendered the operators are links and the number is a GET form; a range sends its ends as num.f.amount.from and num.f.amount.to, and the slider needs the script and .NET, so it is left out. A filter that is not on yet starts with its default operator: switch it to a range from its tag.

```razor demo="DataListNumberFilterExample"
@* A number filter: the amount of an invoice. Add the Amount filter and type a number, choose an operator (is greater than, is at most, is between...) or move the slider; a range has a From and a To field, either of
   which may stay empty, and a slider with two ends. The tag writes the number in the culture of the user and the number format of the filter ("Amount is at least 100.00"). Each applied change is a history entry
   (num.f.amount.gte=100). Statically rendered the operators are links and the number is a GET form (a range sends num.f.amount.from and num.f.amount.to); there is no slider without the script and .NET. *@
<div class="w-full" data-testid="list-number">
    <KlyDataList TItem="Invoice" Label="Invoices with an amount filter" Schema="InvoiceNumberFilterData.Schema" Items="InvoiceData.All" UrlKey="num" />
</div>
```

### Date filters

A date filter has the operators is, is not, is before, is after and is between. A single day is typed in a date field with a calendar; a range is picked on a range calendar, and the second click applies it (the first one applies nothing). Presets by operator are computed in the time zone of the user: Today, Yesterday and Start of month for is and is not; Today, 7 days ago and Start of month for is before; Today, 7 days ago and Start of year for is after; Today, Last 7 days, Last 30 days, This month, Last month and Year to date for a range. WithMaxRangeDays limits a range in the editor only (92 days here; a range in the URL or on the server is not checked): the calendar leaves out the days beyond it, and a preset that is longer keeps its last day. A filter exact to the hour or the minute (DataListFilter.Date(DateGranularity.Minute)) adds a time field and filters on the instant in the time zone of the user; one exact to the second keeps its tag and applies but has no editor. Statically rendered the presets are links and the day is a GET form with native date fields (a range sends dat.f.issued.from and dat.f.issued.to); on a timed filter a bound that is a whole day gets a date field, so applying the form keeps it a whole day, and a bound with a time gets a date-time field in the time zone of the user (the server reads a date-time without an offset in that zone); the script of Klyroo.Table leaves the time zone of the browser in a cookie (klyroo-timezone, path / or the path base, SameSite=Lax, about 13 months) that static renders and prerenders read through AddKlyrooServer() of the package Klyroo.UI.Server (call it in the server Program.cs; without it a static render cuts days in UTC and Development logs one warning), so the days are the user's; only the very first visit, before any script ran, a cookie with an unknown zone, or an app without AddKlyrooServer(), falls back to UTC. A single day picked on a timed filter, or from a preset, covers the whole local day (is Today, is not, before and after use its start and its end); with a time it is that hour or minute.

```razor demo="DataListDateFilterExample"
@* A date filter: the day an invoice was issued. Add the Issued filter and pick a day, or choose before, after or between; presets (Today, Yesterday, Start of month, Last 7 days...) are computed in the time zone of
   the user, and a range is picked on a range calendar whose second click applies it. This filter allows ranges of 92 days at most. The tag writes the days in the culture of the user ("Issued is between 1/3/2026 – 1/9/2026").
   Statically rendered the presets are links and the day is a GET form with a native date field; the range is two date fields, and the days are those of the time zone the browser left in the klyroo-timezone cookie (UTC on the very first visit). *@
<div class="w-full" data-testid="list-date">
    <KlyDataList TItem="Invoice" Label="Invoices with a date filter" Schema="InvoiceDateFilterData.Schema" Items="InvoiceData.All" UrlKey="dat" />
</div>
```

## API

### `KlyDataListFilterTags<TItem>`

One tag per active filter ("Status is Active, Paused +2"). A click opens the editor of the filter in a popover, and the remove button takes the filter off.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `ApplyMode` | `DataListApplyMode` | `DataListApplyMode.Live` | Whether the editors apply each change at once ( Live ) or wait for an Apply button ( Submit ). Values: `Live`, `Submit`. |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `ShowAdd` | `bool` | `false` | Shows the add filter button ( KlyDataListAddFilter`1 ) after the tags. False by default; the default layout of the list shows it. |
| `ShowClear` | `bool` | `false` | Shows the clear filters button ( KlyDataListClearFilters`1 ) after the tags. False by default; the default layout of the list shows it. |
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

### `KlyDataListAddFilter<TItem>`

The add filter button: a menu that lists the filters of the schema that are not on, and opens the editor of the one you pick. With many filters the menu gets a search field ( SearchFrom ).

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `ApplyMode` | `DataListApplyMode` | `DataListApplyMode.Live` | Whether the editors apply each change at once ( Live ) or wait for an Apply button ( Submit ). Values: `Live`, `Submit`. |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `SearchFrom` | `int` | `8` | The number of filters from which the menu has a search field. Defaults to 8. |
| `Size` | `KlySize?` |  | The size of the button. Defaults to small. Values: `Xs`, `Sm`, `Md`, `Lg`, `Xl`. |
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

### `KlyDataListClearFilters<TItem>`

A button that takes every filter off and goes back to the first page; the search, the sort and the page size stay. It shows only while a filter is on.

#### Parameters

| Name | Type | Description |
| :--- | :--- | :--- |
| `Class` | `string` | Classes added to the root element, merged last so they win over the theme. |
| `Label` | `string` | The text of the button. Without it, the localized "Clear filters". |
| `Size` | `KlySize?` | The size of the button. Defaults to small. Values: `Xs`, `Sm`, `Md`, `Lg`, `Xl`. |
| `Ui` | `DataListUi` | Per-instance classes for each slot. |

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
