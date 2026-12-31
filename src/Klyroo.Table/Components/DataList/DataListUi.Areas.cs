namespace Klyroo.Table;

/// <summary>Classes for the toolbar items above the rows: search, result count, refresh, export, layout switch, view toggle and bulk actions menu, in <see cref="DataListUi.Toolbar"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListToolbarUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListToolbarUi() { }

    /// <summary>The row that holds the search field, the result count and the refresh button in the default layout.</summary>
    public string? Root { get; init; }

    /// <summary>The search form of <see cref="KlyDataListSearch{TItem}"/>.</summary>
    public string? Search { get; init; }

    /// <summary>The wrapper around the search input and its clear button.</summary>
    public string? SearchField { get; init; }

    /// <summary>The search input.</summary>
    public string? SearchInput { get; init; }

    /// <summary>The button that clears the search text.</summary>
    public string? SearchClear { get; init; }

    /// <summary>The icon of the clear button of the search field.</summary>
    public string? SearchClearIcon { get; init; }

    /// <summary>The submit button of the search form, shown in a statically rendered list.</summary>
    public string? SearchSubmit { get; init; }

    /// <summary>The text that gives the number of results.</summary>
    public string? ResultCount { get; init; }

    /// <summary>The refresh button of <see cref="KlyDataListRefresh{TItem}"/>.</summary>
    public string? Refresh { get; init; }

    /// <summary>The icon of the refresh button.</summary>
    public string? RefreshIcon { get; init; }

    /// <summary>The icon of the refresh button while the rows load again.</summary>
    public string? RefreshIconBusy { get; init; }

    /// <summary>The container of the button of <see cref="KlyDataListExport{TItem}"/>.</summary>
    public string? Export { get; init; }

    /// <summary>The message that says why an export was refused or failed.</summary>
    public string? ExportMessage { get; init; }

    /// <summary>The root of <see cref="KlyDataListLayoutSwitch{TItem}"/>.</summary>
    public string? LayoutSwitch { get; init; }

    /// <summary>One button of the layout switch.</summary>
    public string? LayoutOption { get; init; }

    /// <summary>The button of <see cref="KlyDataListViewToggle{TItem}"/>.</summary>
    public string? ViewToggle { get; init; }

    /// <summary>The trigger button of <see cref="KlyDataListActionsDropdown{TItem}"/>.</summary>
    public string? ActionsDropdown { get; init; }
}

/// <summary>Classes for the table, its body rows and cells, and what it shows in place of rows, in <see cref="DataListUi.Table"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListTableUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListTableUi() { }

    /// <summary>The scrolling region around the table.</summary>
    public string? Root { get; init; }

    /// <summary>The <c>table</c> element.</summary>
    public string? Table { get; init; }

    /// <summary>The visually hidden caption of the table.</summary>
    public string? Caption { get; init; }

    /// <summary>The table body.</summary>
    public string? Body { get; init; }

    /// <summary>A table row.</summary>
    public string? Row { get; init; }

    /// <summary>Added to a row while it is ticked.</summary>
    public string? RowSelected { get; init; }

    /// <summary>Added to a row that runs <see cref="KlyDataListTable{TItem}.OnRowClick"/>.</summary>
    public string? RowClickable { get; init; }

    /// <summary>Added to a row that is a link (<see cref="KlyDataListTable{TItem}.RowHref"/>).</summary>
    public string? RowLinked { get; init; }

    /// <summary>The link that covers a row with a <see cref="KlyDataListTable{TItem}.RowHref"/>.</summary>
    public string? RowLink { get; init; }

    /// <summary>A body cell.</summary>
    public string? Cell { get; init; }

    /// <summary>Added to a body cell whose content is aligned to the start.</summary>
    public string? CellStart { get; init; }

    /// <summary>Added to a body cell whose content is centered.</summary>
    public string? CellCenter { get; init; }

    /// <summary>Added to a body cell whose content is aligned to the end.</summary>
    public string? CellEnd { get; init; }

    /// <summary>Added to a body cell pinned to the start edge.</summary>
    public string? CellPinnedStart { get; init; }

    /// <summary>Added to a body cell pinned to the end edge.</summary>
    public string? CellPinnedEnd { get; init; }

    /// <summary>Added to the cells of a column that has a fixed width.</summary>
    public string? CellSized { get; init; }

    /// <summary>The cell that holds the empty state of the table.</summary>
    public string? Empty { get; init; }

    /// <summary>A placeholder bar shown in a cell while the first rows load.</summary>
    public string? Skeleton { get; init; }

    /// <summary>The error state shown when a load failed.</summary>
    public string? Error { get; init; }

    /// <summary>The progress indicator drawn at the top of the table while rows reload.</summary>
    public string? ProgressLine { get; init; }

    /// <summary>The moving bar inside the progress indicator.</summary>
    public string? ProgressLineBar { get; init; }
}

/// <summary>Classes for the table header: its cells, the sort buttons, the column menus and the resize handles, in <see cref="DataListUi.Header"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListHeaderUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListHeaderUi() { }

    /// <summary>The table header section.</summary>
    public string? Root { get; init; }

    /// <summary>A header cell.</summary>
    public string? Cell { get; init; }

    /// <summary>Added to a header cell whose text is aligned to the start.</summary>
    public string? CellStart { get; init; }

    /// <summary>Added to a header cell whose text is centered.</summary>
    public string? CellCenter { get; init; }

    /// <summary>Added to a header cell whose text is aligned to the end.</summary>
    public string? CellEnd { get; init; }

    /// <summary>Added to a header cell pinned to the start edge.</summary>
    public string? CellPinnedStart { get; init; }

    /// <summary>Added to a header cell pinned to the end edge.</summary>
    public string? CellPinnedEnd { get; init; }

    /// <summary>The header cell of a column group (<see cref="KlyDataListColumnGroup{TItem}"/>), added to the classes of <c>th</c>.</summary>
    public string? GroupCell { get; init; }

    /// <summary>The content wrapper of a header cell.</summary>
    public string? Content { get; init; }

    /// <summary>The wrapper of the header menu of a column.</summary>
    public string? Menu { get; init; }

    /// <summary>The button that opens the header menu of a column.</summary>
    public string? MenuTrigger { get; init; }

    /// <summary>The button of a header cell that sorts by its column.</summary>
    public string? SortButton { get; init; }

    /// <summary>The sort direction icon of a header cell.</summary>
    public string? SortIcon { get; init; }

    /// <summary>The sort direction icon of the header cell the rows are sorted by.</summary>
    public string? SortIconActive { get; init; }

    /// <summary>The resize handle at the end edge of a header cell.</summary>
    public string? ResizeHandle { get; init; }
}

/// <summary>Classes for the row of filter fields under the header (<see cref="KlyDataListTable{TItem}.FilterRow"/>), in <see cref="DataListUi.FilterRow"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListFilterRowUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListFilterRowUi() { }

    /// <summary>The row of filter fields under the header (<see cref="KlyDataListTable{TItem}.FilterRow"/>), added to the classes of <c>tr</c>.</summary>
    public string? Root { get; init; }

    /// <summary>A cell of the filter row, added to the classes of <c>th</c>.</summary>
    public string? Cell { get; init; }

    /// <summary>The field and the clear button of a cell of the filter row.</summary>
    public string? Field { get; init; }

    /// <summary>The button that takes the filter of a column off in the filter row.</summary>
    public string? Clear { get; init; }

    /// <summary>The icon of the clear button of the filter row.</summary>
    public string? ClearIcon { get; init; }
}

/// <summary>Classes for the summary rows at the foot of the table, in <see cref="DataListUi.Footer"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListFooterUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListFooterUi() { }

    /// <summary>The table footer section that holds the summary rows.</summary>
    public string? Root { get; init; }

    /// <summary>A summary row of the footer.</summary>
    public string? Row { get; init; }

    /// <summary>A cell of a summary row.</summary>
    public string? Cell { get; init; }

    /// <summary>Added to a footer cell pinned to the start edge.</summary>
    public string? CellPinnedStart { get; init; }

    /// <summary>Added to a footer cell pinned to the end edge.</summary>
    public string? CellPinnedEnd { get; init; }

    /// <summary>The label of a summary row.</summary>
    public string? Label { get; init; }
}

/// <summary>Classes for the headers of the row groups (<see cref="KlyDataListTable{TItem}.GroupBy"/>), in <see cref="DataListUi.Groups"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListGroupsUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListGroupsUi() { }

    /// <summary>The group header row of the table.</summary>
    public string? Row { get; init; }

    /// <summary>The cell of a group header row.</summary>
    public string? Cell { get; init; }

    /// <summary>The root of <see cref="KlyDataListGroupHeader{TItem}"/>.</summary>
    public string? Header { get; init; }

    /// <summary>The fold button of a group header.</summary>
    public string? Toggle { get; init; }

    /// <summary>The chevron of the fold button.</summary>
    public string? Chevron { get; init; }

    /// <summary>Added to the chevron while the group is open.</summary>
    public string? ChevronExpanded { get; init; }

    /// <summary>The label of a group.</summary>
    public string? Label { get; init; }

    /// <summary>The summary badge beside the label of a group.</summary>
    public string? Summary { get; init; }
}

/// <summary>Classes for the tree cells of a table with a <see cref="KlyDataListTable{TItem}.Tree"/>, in <see cref="DataListUi.Tree"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListTreeUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListTreeUi() { }

    /// <summary>The cell that holds the tree rails, the toggle and the content.</summary>
    public string? Cell { get; init; }

    /// <summary>A rail segment with no line.</summary>
    public string? RailBlank { get; init; }

    /// <summary>A rail segment with a vertical line that continues to the next sibling of an ancestor.</summary>
    public string? RailPass { get; init; }

    /// <summary>A rail segment with a branch to a node that has later siblings.</summary>
    public string? RailBranch { get; init; }

    /// <summary>A rail segment with a branch to the last node of its level.</summary>
    public string? RailLast { get; init; }

    /// <summary>The expand and collapse button of a branch node.</summary>
    public string? Toggle { get; init; }

    /// <summary>The chevron of the toggle.</summary>
    public string? Chevron { get; init; }

    /// <summary>Added to the chevron while the node is open.</summary>
    public string? ChevronExpanded { get; init; }

    /// <summary>The icon that takes the place of the chevron while the children of a node load.</summary>
    public string? LoadingIcon { get; init; }

    /// <summary>The spacer that takes the place of the toggle on a leaf node.</summary>
    public string? Spacer { get; init; }

    /// <summary>The cell content next to the toggle.</summary>
    public string? Content { get; init; }

    /// <summary>The row under an expanded node that says its children load, could not be loaded or do not exist.</summary>
    public string? StatusRow { get; init; }

    /// <summary>The cell of that row.</summary>
    public string? StatusCell { get; init; }

    /// <summary>The text shown while the children of a node load, or when it has none.</summary>
    public string? Status { get; init; }

    /// <summary>The block shown when the children of a node could not be loaded.</summary>
    public string? Error { get; init; }

    /// <summary>The message inside that block.</summary>
    public string? ErrorText { get; init; }
}

/// <summary>Classes for the detail rows of a table with a <see cref="KlyDataListTable{TItem}.DetailTemplate"/>, in <see cref="DataListUi.Detail"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListDetailUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListDetailUi() { }

    /// <summary>The full-width row under an open row.</summary>
    public string? Row { get; init; }

    /// <summary>The cell of that row, which holds the template.</summary>
    public string? Cell { get; init; }

    /// <summary>The button that opens and closes the detail row.</summary>
    public string? Toggle { get; init; }
}

/// <summary>Classes for the editors of a table with an <see cref="KlyDataListTable{TItem}.EditMode"/>, in <see cref="DataListUi.Editing"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListEditingUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListEditingUi() { }

    /// <summary>The editor of a cell being edited and its message.</summary>
    public string? Editor { get; init; }

    /// <summary>The message of a refused value under a cell editor.</summary>
    public string? Error { get; init; }

    /// <summary>The Save and Cancel buttons of a row being edited (<see cref="DataListEditMode.Row"/>).</summary>
    public string? RowActions { get; init; }
}

/// <summary>Classes for the cards of <see cref="KlyDataListGrid{TItem}"/>, in <see cref="DataListUi.Grid"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListGridUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListGridUi() { }

    /// <summary>The root of <see cref="KlyDataListGrid{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The header row of the grid that holds the select all box.</summary>
    public string? Header { get; init; }

    /// <summary>The container of the cards.</summary>
    public string? Cards { get; init; }

    /// <summary>One card.</summary>
    public string? Card { get; init; }

    /// <summary>The top of a card: selection box and row actions.</summary>
    public string? CardTop { get; init; }

    /// <summary>The body of a card.</summary>
    public string? CardBody { get; init; }

    /// <summary>The list of fields of a card.</summary>
    public string? CardFields { get; init; }

    /// <summary>One field of a card.</summary>
    public string? CardField { get; init; }

    /// <summary>The label of a field of a card.</summary>
    public string? CardFieldLabel { get; init; }

    /// <summary>The value of a field of a card.</summary>
    public string? CardFieldValue { get; init; }

    /// <summary>The container of one group of cards.</summary>
    public string? Group { get; init; }

    /// <summary>The header of one group of cards.</summary>
    public string? GroupHeader { get; init; }

    /// <summary>The container of the empty state of the grid.</summary>
    public string? Empty { get; init; }
}

/// <summary>Classes for the compact rows of a <see cref="DataListRowSummary{TItem}"/>, in <see cref="DataListUi.RowSummary"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListRowSummaryUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListRowSummaryUi() { }

    /// <summary>The header of the summary row list that holds the select all box.</summary>
    public string? Header { get; init; }

    /// <summary>The list of summary rows.</summary>
    public string? List { get; init; }

    /// <summary>One summary row.</summary>
    public string? Row { get; init; }

    /// <summary>The group header in the summary row list.</summary>
    public string? GroupRow { get; init; }

    /// <summary>The leading content of a summary row.</summary>
    public string? Leading { get; init; }

    /// <summary>The text block of a summary row.</summary>
    public string? Body { get; init; }

    /// <summary>The title of a summary row.</summary>
    public string? Title { get; init; }

    /// <summary>The title of a summary row when it is a link.</summary>
    public string? TitleLink { get; init; }

    /// <summary>The title of a summary row when it is a button.</summary>
    public string? TitleButton { get; init; }

    /// <summary>The second line of a summary row: status and details.</summary>
    public string? Meta { get; init; }

    /// <summary>The status content of a summary row.</summary>
    public string? Status { get; init; }

    /// <summary>The details text of a summary row.</summary>
    public string? Details { get; init; }

    /// <summary>The row actions of a summary row.</summary>
    public string? Actions { get; init; }
}

/// <summary>Classes for <see cref="KlyDataListPagination{TItem}"/> and its page size picker, in <see cref="DataListUi.Pagination"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListPaginationUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListPaginationUi() { }

    /// <summary>The container of <see cref="KlyDataListPagination{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The page size picker with its label.</summary>
    public string? PageSize { get; init; }

    /// <summary>The label of the page size picker.</summary>
    public string? PageSizeLabel { get; init; }

    /// <summary>The select of the page size picker.</summary>
    public string? PageSizeSelect { get; init; }

    /// <summary>The form around the page size picker in a statically rendered list.</summary>
    public string? PageSizeForm { get; init; }
}

/// <summary>Classes for <see cref="KlyDataListInfiniteLoader{TItem}"/>, which loads the next page of a list that pages by cursor, in <see cref="DataListUi.InfiniteLoader"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListInfiniteLoaderUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListInfiniteLoaderUi() { }

    /// <summary>The root of <see cref="KlyDataListInfiniteLoader{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The live region of the Load more button.</summary>
    public string? Status { get; init; }

    /// <summary>The text shown after the last page has loaded.</summary>
    public string? End { get; init; }

    /// <summary>The button that shows the page before the rows on screen, in a list with <c>BackwardPaging</c>.</summary>
    public string? Previous { get; init; }

    /// <summary>The button that goes back to the first rows when a cursor in the address matches nothing.</summary>
    public string? Reset { get; init; }

    /// <summary>The block shown when loading the next page failed.</summary>
    public string? Error { get; init; }

    /// <summary>The message inside that block.</summary>
    public string? ErrorText { get; init; }
}

/// <summary>Classes for the filter tags, the menu that adds a filter and the popover that holds an editor, in <see cref="DataListUi.Filters"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListFiltersUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListFiltersUi() { }

    /// <summary>The container of the filter tags and of the add and clear buttons.</summary>
    public string? Root { get; init; }

    /// <summary>The list of filter tags.</summary>
    public string? Tags { get; init; }

    /// <summary>One filter tag.</summary>
    public string? Tag { get; init; }

    /// <summary>The button of a filter tag that opens its editor.</summary>
    public string? TagButton { get; init; }

    /// <summary>The name of the filter inside a tag.</summary>
    public string? TagLabel { get; init; }

    /// <summary>The operator text inside a tag.</summary>
    public string? TagOperator { get; init; }

    /// <summary>The value text inside a tag.</summary>
    public string? TagValue { get; init; }

    /// <summary>The button that removes a filter from its tag.</summary>
    public string? TagRemove { get; init; }

    /// <summary>The icon of the remove button of a tag.</summary>
    public string? TagRemoveIcon { get; init; }

    /// <summary>The add filter button of <see cref="KlyDataListAddFilter{TItem}"/>.</summary>
    public string? Add { get; init; }

    /// <summary>The clear filters button of <see cref="KlyDataListClearFilters{TItem}"/>.</summary>
    public string? Clear { get; init; }

    /// <summary>The menu that lists the filters in <see cref="KlyDataListAddFilter{TItem}"/>.</summary>
    public string? Menu { get; init; }

    /// <summary>The header of the add filter menu.</summary>
    public string? MenuHeader { get; init; }

    /// <summary>One entry of the add filter menu.</summary>
    public string? MenuItem { get; init; }

    /// <summary>The button that goes back from an editor to the add filter menu.</summary>
    public string? Back { get; init; }

    /// <summary>The popover that holds a filter editor.</summary>
    public string? Popover { get; init; }

    /// <summary>Added to the popover of an editor that needs more room.</summary>
    public string? PopoverWide { get; init; }
}

/// <summary>Classes for the editor of a filter (<see cref="KlyDataListFilterEditor{TItem}"/>), wherever it shows, in <see cref="DataListUi.FilterEditor"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListFilterEditorUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListFilterEditorUi() { }

    /// <summary>The root of <see cref="KlyDataListFilterEditor{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The name of the filter above its editor.</summary>
    public string? Title { get; init; }

    /// <summary>A section of an editor.</summary>
    public string? Section { get; init; }

    /// <summary>A labelled field inside a filter editor.</summary>
    public string? Field { get; init; }

    /// <summary>The label of a field inside a filter editor.</summary>
    public string? FieldLabel { get; init; }

    /// <summary>The operator select of a filter editor.</summary>
    public string? Operator { get; init; }

    /// <summary>The group of operator choices of an editor.</summary>
    public string? Choices { get; init; }

    /// <summary>The value input of a filter editor.</summary>
    public string? Input { get; init; }

    /// <summary>The container of the inputs of a range filter.</summary>
    public string? Range { get; init; }

    /// <summary>The slider of a number range filter.</summary>
    public string? RangeSlider { get; init; }

    /// <summary>The group of preset buttons of a date filter editor.</summary>
    public string? Presets { get; init; }

    /// <summary>The line that reads back the range of a filter.</summary>
    public string? Hint { get; init; }

    /// <summary>The list of options of an option filter editor.</summary>
    public string? Options { get; init; }

    /// <summary>One option of an option filter editor.</summary>
    public string? Option { get; init; }

    /// <summary>The link of an option in a statically rendered editor.</summary>
    public string? OptionLink { get; init; }

    /// <summary>The checkbox of an option.</summary>
    public string? OptionCheck { get; init; }

    /// <summary>The count shown next to an option when its filter has facets.</summary>
    public string? OptionCount { get; init; }

    /// <summary>The text shown when an option filter has no options.</summary>
    public string? Empty { get; init; }

    /// <summary>The row of Apply, Cancel and Reset buttons of an editor.</summary>
    public string? Actions { get; init; }

    /// <summary>The label of a native input of the statically rendered filter forms.</summary>
    public string? NativeLabel { get; init; }

    /// <summary>A native input of the statically rendered filter forms.</summary>
    public string? NativeInput { get; init; }
}

/// <summary>Classes for <see cref="KlyDataListFilterPanel{TItem}"/>, in <see cref="DataListUi.FilterPanel"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListFilterPanelUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListFilterPanelUi() { }

    /// <summary>The root of <see cref="KlyDataListFilterPanel{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The header of the filter panel.</summary>
    public string? Header { get; init; }

    /// <summary>The title of the filter panel.</summary>
    public string? Title { get; init; }

    /// <summary>The count of active filters in the header of the panel.</summary>
    public string? Count { get; init; }

    /// <summary>The line under the title of the filter panel.</summary>
    public string? Description { get; init; }

    /// <summary>One collapsible section of the filter panel, one per filter.</summary>
    public string? Section { get; init; }

    /// <summary>The button that opens or closes a section of the panel.</summary>
    public string? Trigger { get; init; }

    /// <summary>The content of a section of the panel.</summary>
    public string? Content { get; init; }

    /// <summary>The editor inside a section of the panel.</summary>
    public string? Editor { get; init; }

    /// <summary>The footer of the panel that holds the Apply and Reset buttons.</summary>
    public string? Footer { get; init; }

    /// <summary>The text shown when the schema has no filters.</summary>
    public string? Empty { get; init; }

    /// <summary>The live region that announces the number of results.</summary>
    public string? Results { get; init; }
}

/// <summary>Classes for the checkbox column and <see cref="KlyDataListSelectionActions{TItem}"/>, in <see cref="DataListUi.Selection"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListSelectionUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListSelectionUi() { }

    /// <summary>The root of <see cref="KlyDataListSelectionActions{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The bar that shows the selection count and the bulk actions.</summary>
    public string? Bar { get; init; }

    /// <summary>The text that gives the number of selected rows.</summary>
    public string? Count { get; init; }

    /// <summary>The live region that announces the selection to assistive technologies.</summary>
    public string? Live { get; init; }

    /// <summary>The buttons that switch between the ticked rows and every result.</summary>
    public string? Scope { get; init; }

    /// <summary>The group of action buttons in the selection bar.</summary>
    public string? Group { get; init; }

    /// <summary>The cell of the selection checkbox column, header and body.</summary>
    public string? Cell { get; init; }
}

/// <summary>Classes for the actions of a row (<see cref="KlyDataListRowActions{TItem}"/>), in <see cref="DataListUi.RowActions"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListRowActionsUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListRowActionsUi() { }

    /// <summary>The root of <see cref="KlyDataListRowActions{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The cell of the row actions column, header and body.</summary>
    public string? Cell { get; init; }

    /// <summary>The inline buttons of the row actions.</summary>
    public string? Inline { get; init; }

    /// <summary>The menu of the row actions that do not fit inline.</summary>
    public string? Menu { get; init; }

    /// <summary>The single button that opens the row actions sheet on a phone.</summary>
    public string? Phone { get; init; }
}

/// <summary>Classes for the sheet that lists the row actions on a phone, in <see cref="DataListUi.Sheet"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListSheetUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListSheetUi() { }

    /// <summary>The list of actions inside the phone sheet.</summary>
    public string? List { get; init; }

    /// <summary>The divider between groups of actions in the sheet.</summary>
    public string? Divider { get; init; }

    /// <summary>One entry of the sheet.</summary>
    public string? Entry { get; init; }

    /// <summary>The heading of a submenu in the sheet.</summary>
    public string? Heading { get; init; }

    /// <summary>The button or link of an action in the sheet.</summary>
    public string? Item { get; init; }

    /// <summary>The text that says why an action is disabled, in the sheet.</summary>
    public string? Reason { get; init; }

    /// <summary>The icon of an action in the sheet.</summary>
    public string? Icon { get; init; }
}

/// <summary>Classes for <see cref="KlyDataListColumnPanel{TItem}"/>, where the user shows, orders and pins columns, in <see cref="DataListUi.Columns"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListColumnsUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListColumnsUi() { }

    /// <summary>The root of <see cref="KlyDataListColumnPanel{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The popover of the columns panel.</summary>
    public string? Popover { get; init; }

    /// <summary>The content of the columns popover.</summary>
    public string? Content { get; init; }

    /// <summary>The header of the columns popover.</summary>
    public string? Header { get; init; }

    /// <summary>The title of the columns popover.</summary>
    public string? Title { get; init; }

    /// <summary>The count of visible columns in the header of the popover.</summary>
    public string? Count { get; init; }

    /// <summary>The search field of the panel.</summary>
    public string? Search { get; init; }

    /// <summary>The hint that says one column must stay visible.</summary>
    public string? Hint { get; init; }

    /// <summary>The list of columns.</summary>
    public string? List { get; init; }

    /// <summary>One column of the list.</summary>
    public string? Item { get; init; }

    /// <summary>The drag grip of a column.</summary>
    public string? Grip { get; init; }

    /// <summary>The label of a column, with its checkbox.</summary>
    public string? Label { get; init; }

    /// <summary>The pin and move controls of a column.</summary>
    public string? Actions { get; init; }

    /// <summary>The group of pin buttons of a column.</summary>
    public string? PinGroup { get; init; }

    /// <summary>An icon button of the panel.</summary>
    public string? IconButton { get; init; }

    /// <summary>Added to an icon button that is on, such as a pinned column.</summary>
    public string? IconButtonActive { get; init; }

    /// <summary>The row with the show all and reset buttons.</summary>
    public string? All { get; init; }

    /// <summary>The live region that announces column changes.</summary>
    public string? Live { get; init; }
}

/// <summary>Classes for <see cref="KlyDataListSortMenu{TItem}"/>, with the order of several sorted fields, in <see cref="DataListUi.Sort"/>. Each is merged with the classes of the theme.</summary>
public sealed record DataListSortUi
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListSortUi() { }

    /// <summary>The trigger button of <see cref="KlyDataListSortMenu{TItem}"/>.</summary>
    public string? Root { get; init; }

    /// <summary>The popover of the sort menu.</summary>
    public string? Popover { get; init; }

    /// <summary>The content of the sort popover.</summary>
    public string? Content { get; init; }

    /// <summary>The header of the sort popover.</summary>
    public string? Header { get; init; }

    /// <summary>The title of the sort popover.</summary>
    public string? Title { get; init; }

    /// <summary>The group of the ascending and descending buttons.</summary>
    public string? Directions { get; init; }

    /// <summary>One direction button.</summary>
    public string? Direction { get; init; }

    /// <summary>The list of sortable fields.</summary>
    public string? List { get; init; }

    /// <summary>One sortable field of the list.</summary>
    public string? Item { get; init; }

    /// <summary>The block of the sort menu that lists the fields the rows are sorted by, in order.</summary>
    public string? Order { get; init; }

    /// <summary>The heading of that block.</summary>
    public string? OrderHeading { get; init; }

    /// <summary>The list of the fields in order.</summary>
    public string? OrderList { get; init; }

    /// <summary>One field of the list.</summary>
    public string? OrderItem { get; init; }

    /// <summary>The rank of a field.</summary>
    public string? OrderIndex { get; init; }

    /// <summary>The buttons of a field: direction, move and remove.</summary>
    public string? OrderControls { get; init; }

    /// <summary>One of those buttons.</summary>
    public string? OrderButton { get; init; }
}
