using Klyroo.UI.Theming;

namespace Klyroo.Table;

/// <summary>
/// Classes for the slots of one data list and its parts (<see cref="KlyDataList{TItem}"/>, <see cref="KlyDataListTable{TItem}"/>, <see cref="KlyDataListPagination{TItem}"/>...), merged with the classes of the theme.
/// <see cref="Root"/> is the outer element; the others are grouped by area: <c>new DataListUi { Root = "gap-3", Toolbar = new() { ResultCount = "font-medium" } }</c>.
/// </summary>
public sealed record DataListUi : IKlySlotOverrides
{
    /// <summary>Creates an override set that changes no slot.</summary>
    public DataListUi() { }

    /// <summary>The outer element of the list.</summary>
    public string? Root { get; init; }

    /// <summary>Classes for the toolbar items above the rows: search, result count, refresh, export, layout switch, view toggle and bulk actions menu.</summary>
    public DataListToolbarUi? Toolbar { get; init; }

    /// <summary>Classes for the table, its body rows and cells, and what it shows in place of rows.</summary>
    public DataListTableUi? Table { get; init; }

    /// <summary>Classes for the table header: its cells, the sort buttons, the column menus and the resize handles.</summary>
    public DataListHeaderUi? Header { get; init; }

    /// <summary>Classes for the row of filter fields under the header (<see cref="KlyDataListTable{TItem}.FilterRow"/>).</summary>
    public DataListFilterRowUi? FilterRow { get; init; }

    /// <summary>Classes for the summary rows at the foot of the table.</summary>
    public DataListFooterUi? Footer { get; init; }

    /// <summary>Classes for the headers of the row groups (<see cref="KlyDataListTable{TItem}.GroupBy"/>).</summary>
    public DataListGroupsUi? Groups { get; init; }

    /// <summary>Classes for the tree cells of a table with a <see cref="KlyDataListTable{TItem}.Tree"/>.</summary>
    public DataListTreeUi? Tree { get; init; }

    /// <summary>Classes for the detail rows of a table with a <see cref="KlyDataListTable{TItem}.DetailTemplate"/>.</summary>
    public DataListDetailUi? Detail { get; init; }

    /// <summary>Classes for the editors of a table with an <see cref="KlyDataListTable{TItem}.EditMode"/>.</summary>
    public DataListEditingUi? Editing { get; init; }

    /// <summary>Classes for the cards of <see cref="KlyDataListGrid{TItem}"/>.</summary>
    public DataListGridUi? Grid { get; init; }

    /// <summary>Classes for the compact rows of a <see cref="DataListRowSummary{TItem}"/>.</summary>
    public DataListRowSummaryUi? RowSummary { get; init; }

    /// <summary>Classes for <see cref="KlyDataListPagination{TItem}"/> and its page size picker.</summary>
    public DataListPaginationUi? Pagination { get; init; }

    /// <summary>Classes for <see cref="KlyDataListInfiniteLoader{TItem}"/>, which loads the next page of a list that pages by cursor.</summary>
    public DataListInfiniteLoaderUi? InfiniteLoader { get; init; }

    /// <summary>Classes for the filter tags, the menu that adds a filter and the popover that holds an editor.</summary>
    public DataListFiltersUi? Filters { get; init; }

    /// <summary>Classes for the editor of a filter (<see cref="KlyDataListFilterEditor{TItem}"/>), wherever it shows.</summary>
    public DataListFilterEditorUi? FilterEditor { get; init; }

    /// <summary>Classes for <see cref="KlyDataListFilterPanel{TItem}"/>.</summary>
    public DataListFilterPanelUi? FilterPanel { get; init; }

    /// <summary>Classes for the checkbox column and <see cref="KlyDataListSelectionActions{TItem}"/>.</summary>
    public DataListSelectionUi? Selection { get; init; }

    /// <summary>Classes for the actions of a row (<see cref="KlyDataListRowActions{TItem}"/>).</summary>
    public DataListRowActionsUi? RowActions { get; init; }

    /// <summary>Classes for the sheet that lists the row actions on a phone.</summary>
    public DataListSheetUi? Sheet { get; init; }

    /// <summary>Classes for <see cref="KlyDataListColumnPanel{TItem}"/>, where the user shows, orders and pins columns.</summary>
    public DataListColumnsUi? Columns { get; init; }

    /// <summary>Classes for <see cref="KlyDataListSortMenu{TItem}"/>, with the order of several sorted fields.</summary>
    public DataListSortUi? Sort { get; init; }

    string? IKlySlotOverrides.For(string slot) => slot switch
    {
        "root" => Root,
        "toolbar" => Toolbar?.Root,
        "search" => Toolbar?.Search,
        "searchField" => Toolbar?.SearchField,
        "searchInput" => Toolbar?.SearchInput,
        "searchClear" => Toolbar?.SearchClear,
        "searchClearIcon" => Toolbar?.SearchClearIcon,
        "searchSubmit" => Toolbar?.SearchSubmit,
        "resultCount" => Toolbar?.ResultCount,
        "refresh" => Toolbar?.Refresh,
        "refreshIcon" => Toolbar?.RefreshIcon,
        "refreshIconBusy" => Toolbar?.RefreshIconBusy,
        "export" => Toolbar?.Export,
        "exportMessage" => Toolbar?.ExportMessage,
        "layoutSwitch" => Toolbar?.LayoutSwitch,
        "layoutOption" => Toolbar?.LayoutOption,
        "viewToggle" => Toolbar?.ViewToggle,
        "actionsDropdown" => Toolbar?.ActionsDropdown,
        "tableRoot" => Table?.Root,
        "table" => Table?.Table,
        "caption" => Table?.Caption,
        "tbody" => Table?.Body,
        "tr" => Table?.Row,
        "rowSelected" => Table?.RowSelected,
        "rowClickable" => Table?.RowClickable,
        "rowLinked" => Table?.RowLinked,
        "rowLink" => Table?.RowLink,
        "td" => Table?.Cell,
        "tdStart" => Table?.CellStart,
        "tdCenter" => Table?.CellCenter,
        "tdEnd" => Table?.CellEnd,
        "tdPinnedStart" => Table?.CellPinnedStart,
        "tdPinnedEnd" => Table?.CellPinnedEnd,
        "colSized" => Table?.CellSized,
        "empty" => Table?.Empty,
        "skeleton" => Table?.Skeleton,
        "error" => Table?.Error,
        "progressLine" => Table?.ProgressLine,
        "progressLineBar" => Table?.ProgressLineBar,
        "thead" => Header?.Root,
        "th" => Header?.Cell,
        "thStart" => Header?.CellStart,
        "thCenter" => Header?.CellCenter,
        "thEnd" => Header?.CellEnd,
        "thPinnedStart" => Header?.CellPinnedStart,
        "thPinnedEnd" => Header?.CellPinnedEnd,
        "thGroup" => Header?.GroupCell,
        "headerCell" => Header?.Content,
        "headerMenu" => Header?.Menu,
        "headerMenuTrigger" => Header?.MenuTrigger,
        "sortButton" => Header?.SortButton,
        "sortIcon" => Header?.SortIcon,
        "sortIconActive" => Header?.SortIconActive,
        "colResize" => Header?.ResizeHandle,
        "filterRow" => FilterRow?.Root,
        "filterRowCell" => FilterRow?.Cell,
        "filterRowField" => FilterRow?.Field,
        "filterRowClear" => FilterRow?.Clear,
        "filterRowClearIcon" => FilterRow?.ClearIcon,
        "tfoot" => Footer?.Root,
        "tfootRow" => Footer?.Row,
        "tfootCell" => Footer?.Cell,
        "tfootCellPinnedStart" => Footer?.CellPinnedStart,
        "tfootCellPinnedEnd" => Footer?.CellPinnedEnd,
        "tfootLabel" => Footer?.Label,
        "groupRow" => Groups?.Row,
        "groupCell" => Groups?.Cell,
        "groupHeader" => Groups?.Header,
        "groupToggle" => Groups?.Toggle,
        "groupChevron" => Groups?.Chevron,
        "groupChevronExpanded" => Groups?.ChevronExpanded,
        "groupLabel" => Groups?.Label,
        "groupSummary" => Groups?.Summary,
        "treeCell" => Tree?.Cell,
        "treeRailBlank" => Tree?.RailBlank,
        "treeRailPass" => Tree?.RailPass,
        "treeRailBranch" => Tree?.RailBranch,
        "treeRailLast" => Tree?.RailLast,
        "treeToggle" => Tree?.Toggle,
        "treeChevron" => Tree?.Chevron,
        "treeChevronExpanded" => Tree?.ChevronExpanded,
        "treeLoadingIcon" => Tree?.LoadingIcon,
        "treeSpacer" => Tree?.Spacer,
        "treeContent" => Tree?.Content,
        "treeStatusRow" => Tree?.StatusRow,
        "treeStatusCell" => Tree?.StatusCell,
        "treeStatus" => Tree?.Status,
        "treeError" => Tree?.Error,
        "treeErrorText" => Tree?.ErrorText,
        "detailRow" => Detail?.Row,
        "detailCell" => Detail?.Cell,
        "detailToggle" => Detail?.Toggle,
        "cellEditor" => Editing?.Editor,
        "cellEditError" => Editing?.Error,
        "rowEditActions" => Editing?.RowActions,
        "gridRoot" => Grid?.Root,
        "gridHeader" => Grid?.Header,
        "grid" => Grid?.Cards,
        "gridCard" => Grid?.Card,
        "gridCardTop" => Grid?.CardTop,
        "gridCardBody" => Grid?.CardBody,
        "gridCardFields" => Grid?.CardFields,
        "gridCardField" => Grid?.CardField,
        "gridCardFieldLabel" => Grid?.CardFieldLabel,
        "gridCardFieldValue" => Grid?.CardFieldValue,
        "gridGroup" => Grid?.Group,
        "gridGroupHeader" => Grid?.GroupHeader,
        "gridEmpty" => Grid?.Empty,
        "summaryHeader" => RowSummary?.Header,
        "summaryList" => RowSummary?.List,
        "summaryRow" => RowSummary?.Row,
        "summaryGroupRow" => RowSummary?.GroupRow,
        "summaryLeading" => RowSummary?.Leading,
        "summaryBody" => RowSummary?.Body,
        "summaryTitle" => RowSummary?.Title,
        "summaryTitleLink" => RowSummary?.TitleLink,
        "summaryTitleButton" => RowSummary?.TitleButton,
        "summaryMeta" => RowSummary?.Meta,
        "summaryStatus" => RowSummary?.Status,
        "summaryDetails" => RowSummary?.Details,
        "summaryActions" => RowSummary?.Actions,
        "pagination" => Pagination?.Root,
        "pageSize" => Pagination?.PageSize,
        "pageSizeLabel" => Pagination?.PageSizeLabel,
        "pageSizeSelect" => Pagination?.PageSizeSelect,
        "pageSizeForm" => Pagination?.PageSizeForm,
        "infiniteLoader" => InfiniteLoader?.Root,
        "infiniteStatus" => InfiniteLoader?.Status,
        "infiniteEnd" => InfiniteLoader?.End,
        "cursorPrevious" => InfiniteLoader?.Previous,
        "cursorReset" => InfiniteLoader?.Reset,
        "loadMoreError" => InfiniteLoader?.Error,
        "loadMoreErrorText" => InfiniteLoader?.ErrorText,
        "filters" => Filters?.Root,
        "filterTags" => Filters?.Tags,
        "filterTag" => Filters?.Tag,
        "filterTagButton" => Filters?.TagButton,
        "filterTagLabel" => Filters?.TagLabel,
        "filterTagOperator" => Filters?.TagOperator,
        "filterTagValue" => Filters?.TagValue,
        "filterTagRemove" => Filters?.TagRemove,
        "filterTagRemoveIcon" => Filters?.TagRemoveIcon,
        "addFilter" => Filters?.Add,
        "clearFilters" => Filters?.Clear,
        "filterMenu" => Filters?.Menu,
        "filterMenuHeader" => Filters?.MenuHeader,
        "filterMenuItem" => Filters?.MenuItem,
        "filterBack" => Filters?.Back,
        "filterPopover" => Filters?.Popover,
        "filterPopoverWide" => Filters?.PopoverWide,
        "filterEditor" => FilterEditor?.Root,
        "filterEditorTitle" => FilterEditor?.Title,
        "filterSection" => FilterEditor?.Section,
        "filterField" => FilterEditor?.Field,
        "filterFieldLabel" => FilterEditor?.FieldLabel,
        "filterOperator" => FilterEditor?.Operator,
        "filterChoices" => FilterEditor?.Choices,
        "filterInput" => FilterEditor?.Input,
        "filterRange" => FilterEditor?.Range,
        "filterRangeSlider" => FilterEditor?.RangeSlider,
        "filterPresets" => FilterEditor?.Presets,
        "filterHint" => FilterEditor?.Hint,
        "filterOptions" => FilterEditor?.Options,
        "filterOption" => FilterEditor?.Option,
        "filterOptionLink" => FilterEditor?.OptionLink,
        "filterOptionCheck" => FilterEditor?.OptionCheck,
        "filterOptionCount" => FilterEditor?.OptionCount,
        "filterEmpty" => FilterEditor?.Empty,
        "filterActions" => FilterEditor?.Actions,
        "filterNativeLabel" => FilterEditor?.NativeLabel,
        "filterNativeInput" => FilterEditor?.NativeInput,
        "filterPanel" => FilterPanel?.Root,
        "filterPanelHeader" => FilterPanel?.Header,
        "filterPanelTitle" => FilterPanel?.Title,
        "filterPanelCount" => FilterPanel?.Count,
        "filterPanelDescription" => FilterPanel?.Description,
        "filterPanelSection" => FilterPanel?.Section,
        "filterPanelTrigger" => FilterPanel?.Trigger,
        "filterPanelContent" => FilterPanel?.Content,
        "filterPanelEditor" => FilterPanel?.Editor,
        "filterPanelFooter" => FilterPanel?.Footer,
        "filterPanelEmpty" => FilterPanel?.Empty,
        "filterPanelResults" => FilterPanel?.Results,
        "selectionActions" => Selection?.Root,
        "selectionBar" => Selection?.Bar,
        "selectionCount" => Selection?.Count,
        "selectionLive" => Selection?.Live,
        "selectionScope" => Selection?.Scope,
        "selectionGroup" => Selection?.Group,
        "selectCell" => Selection?.Cell,
        "rowActions" => RowActions?.Root,
        "rowActionsCell" => RowActions?.Cell,
        "rowActionsInline" => RowActions?.Inline,
        "rowActionsMenu" => RowActions?.Menu,
        "rowActionsPhone" => RowActions?.Phone,
        "sheetList" => Sheet?.List,
        "sheetDivider" => Sheet?.Divider,
        "sheetEntry" => Sheet?.Entry,
        "sheetHeading" => Sheet?.Heading,
        "sheetItem" => Sheet?.Item,
        "sheetReason" => Sheet?.Reason,
        "sheetIcon" => Sheet?.Icon,
        "columnsPanel" => Columns?.Root,
        "columnsPopover" => Columns?.Popover,
        "columnsContent" => Columns?.Content,
        "columnsHeader" => Columns?.Header,
        "columnsTitle" => Columns?.Title,
        "columnsCount" => Columns?.Count,
        "columnsSearch" => Columns?.Search,
        "columnsHint" => Columns?.Hint,
        "columnsList" => Columns?.List,
        "columnsItem" => Columns?.Item,
        "columnsGrip" => Columns?.Grip,
        "columnsLabel" => Columns?.Label,
        "columnsActions" => Columns?.Actions,
        "columnsPinGroup" => Columns?.PinGroup,
        "columnsIconBtn" => Columns?.IconButton,
        "columnsIconBtnActive" => Columns?.IconButtonActive,
        "columnsAll" => Columns?.All,
        "columnsLive" => Columns?.Live,
        "sortMenu" => Sort?.Root,
        "sortMenuPopover" => Sort?.Popover,
        "sortMenuContent" => Sort?.Content,
        "sortMenuHeader" => Sort?.Header,
        "sortMenuTitle" => Sort?.Title,
        "sortMenuDirections" => Sort?.Directions,
        "sortMenuDirection" => Sort?.Direction,
        "sortMenuList" => Sort?.List,
        "sortMenuItem" => Sort?.Item,
        "sortOrder" => Sort?.Order,
        "sortOrderHeading" => Sort?.OrderHeading,
        "sortOrderList" => Sort?.OrderList,
        "sortOrderItem" => Sort?.OrderItem,
        "sortOrderIndex" => Sort?.OrderIndex,
        "sortOrderControls" => Sort?.OrderControls,
        "sortOrderButton" => Sort?.OrderButton,
        _ => null,
    };
}
