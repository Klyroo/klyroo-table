# DataListFilterPanel

Every filter of a data list as a collapsible section, as a sidebar or in a slideover on a phone, with the same editors, limits and history as the filter tags.

## Examples

### Filter panel

KlyDataListFilterPanel lists every filter of the schema as a collapsible section, next to the table as a sidebar: a text field, options with counts, Yes / No / Any, a number or a range with an optional slider, a day or a range of days. The sections use the editors of the filter tags and the Add filter menu, so the operators, the presets, the number and date parsing, the limits and the history are the same: each applied change is a history entry (pnl.f.status=Paid,Pending) and goes back to page 1. A section with a filter on starts expanded (and opens when a tag or the address turns one on) and shows how many values are on, the header shows the total, and Clear filters takes them all off. Each section also shows the number of rows the filters leave ("Results: 120", a live region), which matters in the slideover where the table is hidden. Statically rendered the panel is one GET form and its Apply button sends every field: text, number and date fields (a range as pnl.f.amount.from and pnl.f.amount.to, a day as a whole-day date field in the time zone of the klyroo-timezone cookie, like the other static date forms), a checkbox per option (they share the name of the filter, and the page reads them as one list, so the address carries one parameter per checked option; with the operator is the options are radios, which take one value), and Yes / No / Any radios; only the operators are links, and they apply at once and drop what was typed and not applied. A rule the form cannot edit (is empty, or an include-empty rule written in the address) goes back as it came, so applying never changes a filter you did not touch, and the script of Klyroo.Table leaves blank fields (of filters without a default rule) out of the address. A closed section is found by find-in-page, but without the script of Klyroo.UI a closed section cannot be opened: only the sections with a filter on are open.

```razor demo="DataListFilterPanelExample"
@* The filter panel as a sidebar next to the table: every filter of the schema is a section with the same editors as the filter tags (a text field, options with counts, Yes / No / Any, an amount with a slider,
   an issue date with presets and a calendar). A section with a filter on starts expanded and counts its values; Clear filters takes them all off. Each change applies at once and adds a history entry (pnl.f.*).
   Statically rendered the panel is one GET form: type a customer, an amount or a day and press Apply; the operators, options and Yes / No / Any are links that apply at once. *@
<div class="w-full" data-testid="list-panel">
    <KlyDataList TItem="Invoice" Label="Invoices with a filter panel" Schema="InvoicePanelData.Schema" Items="InvoiceData.All" UrlKey="pnl">
        <div class="grid items-start gap-4 md:grid-cols-[18rem_minmax(0,1fr)]">
            <KlyDataListFilterPanel Description="Narrow the invoices by any of these fields." />
            <div class="flex min-w-0 flex-col gap-3">
                <div class="flex flex-wrap items-center justify-between gap-2">
                    <KlyDataListSearch />
                    <KlyDataListResultCount />
                </div>
                <KlyDataListFilterTags />
                <KlyDataListErrorState />
                <KlyDataListTable Caption="Invoices with a filter panel">
                    <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
                    <KlyDataListFieldColumn Field="customer" />
                    <KlyDataListFieldColumn Field="status" />
                    <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
                    <KlyDataListFieldColumn Field="issued" Format="d" />
                </KlyDataListTable>
                <KlyDataListPagination />
            </div>
        </div>
    </KlyDataList>
</div>
```

### Filter panel in a slideover

The recommended responsive pattern: the panel is a sidebar from the md breakpoint up, and on a phone a Filters button opens the same panel in a KlySlideover. Render the panel twice, once in each place, and hide the one that does not fit with CSS (hidden md:block and md:hidden): both read the one list state, so a filter applied in either shows in the other, and only one is ever on screen. ApplyMode=Submit keeps the changes of all sections until Apply (one history entry) and Reset drops them, and Clear filters stages the removal like any other change (Apply and Reset stay focusable when there is nothing to do, so the keyboard focus is not lost; Apply also takes the text that was typed a moment before); CloseOnApply adds data-kly-close to Apply so the slideover closes as the filters apply, interactive or statically rendered.

```razor demo="DataListFilterPanelSlideoverExample"
@* The recommended responsive pattern: the panel is a sidebar from the md breakpoint up, and on a phone a Filters button opens the same panel in a slideover. Both panels read the one list state, so a filter applied
   in either shows in the other; CSS hides the one that does not fit (hidden md:block, md:hidden), so only one is ever on screen. The panel is in the Submit apply mode with CloseOnApply: the changes of all
   sections wait for Apply (one history entry), Reset drops them, and Apply closes the slideover so the result shows. Statically rendered the panel is one GET form, and Apply closes the slideover as it submits. *@
<div class="w-full" data-testid="list-panel-slideover">
    <KlyDataList TItem="Invoice" Label="Invoices with a filter drawer" Schema="InvoicePanelData.Schema" Items="InvoiceData.All" UrlKey="pns">
        <div class="grid items-start gap-4 md:grid-cols-[18rem_minmax(0,1fr)]">
            <div class="hidden md:block" data-testid="panel-sidebar">
                <KlyDataListFilterPanel ApplyMode="DataListApplyMode.Submit" />
            </div>
            <div class="flex min-w-0 flex-col gap-3">
                <div class="flex flex-wrap items-center justify-between gap-2">
                    <KlySlideover Title="Filters" Side="KlySlideoverSide.Left">
                        <ChildContent>
                            <KlyButton Label="Filters" Variant="KlyButtonVariant.Outline" Color="KlyColor.Neutral" Class="md:hidden" data-testid="open-filters" />
                        </ChildContent>
                        <Body>
                            <KlyDataListFilterPanel ApplyMode="DataListApplyMode.Submit" CloseOnApply="true" />
                        </Body>
                    </KlySlideover>
                    <KlyDataListResultCount />
                </div>
                <KlyDataListErrorState />
                <KlyDataListTable Caption="Invoices with a filter drawer">
                    <KlyDataListFieldColumn Field="id" Title="No." Align="DataListAlign.End" />
                    <KlyDataListFieldColumn Field="customer" />
                    <KlyDataListFieldColumn Field="status" />
                    <KlyDataListFieldColumn Field="amount" Align="DataListAlign.End" Format="C2" />
                </KlyDataListTable>
                <KlyDataListPagination />
            </div>
        </div>
    </KlyDataList>
</div>
```

## API

### `KlyDataListFilterPanel<TItem>`

Every filter of the schema as a collapsible section, with the same editors as the filter tags and the add filter menu. Place it anywhere inside a list: next to the table as a sidebar, or inside a KlySlideover on a small screen. A section that has a filter on starts expanded.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `ApplyMode` | `DataListApplyMode` | `DataListApplyMode.Live` | Whether a change applies at once ( Live , the default) or waits for Apply, with Reset to drop it ( Submit ). Statically rendered, the form always waits for its Apply button. Values: `Live`, `Submit`. |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `CloseOnApply` | `bool` | `false` | Adds data-kly-close to the Apply button, so that a KlySlideover (or a modal) around the panel closes when the filters apply, with no round trip. It has no effect on the Live apply mode, which has no Apply button when interactive. |
| `Description` | `string` |  | A line under the title of the panel. Without it nothing is shown. |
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
