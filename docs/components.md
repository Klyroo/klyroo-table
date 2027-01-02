# Components

11 pages, each with the live examples above their code, then the parameters, events and slots of its components. The [API reference](api-reference.md) lists every public type.

## All components

- [DataList](components/data-list.md)\
  A table of rows loaded in memory, from a provider or from a database query (a Queryable, run asynchronously by the executor of Klyroo.Query.EntityFrameworkCore), with search, sortable columns, pagination, a result count, loading, empty and error states, and its state in the URL.
- [DataListFilters](components/data-list-filters.md)\
  Filters of a data list: filter tags with an editor in a popover, the Add filter menu, Clear filters, text, option, yes / no, number and date filters, in Live or Submit mode.
- [DataListFilterPanel](components/data-list-filter-panel.md)\
  Every filter of a data list as a collapsible section, as a sidebar or in a slideover on a phone, with the same editors, limits and history as the filter tags.
- [DataListFacets](components/data-list-facets.md)\
  Counts next to the options of a filter (facets) and option filters that load their options from a remote source.
- [DataListSelection](components/data-list-selection.md)\
  Row selection, a bar of bulk actions with an every-result scope and a toolbar menu of actions, for a list in memory and for a provider.
- [DataListCursor](components/data-list-cursor.md)\
  Keyset cursor paging with an infinite loader (automatic scroll sentinel or manual Load more, inline retry on error, link fallback in static SSR) and opt-in row virtualization.
- [DataListColumns](components/data-list-columns.md)\
  The column panel of a data list: show or hide columns, show or hide them all, reorder by dragging or with buttons, pin to either edge, resize by pointer or keyboard, and remember it all in a cookie that the server reads at the first paint.
- [DataListEditing](components/data-list-editing.md)\
  A table that works like a spreadsheet: cells or whole rows edited in place (EditMode on KlyDataListTable, Editable on a typed column) with checks and a commit handler, and a row of filter fields under the header (FilterRow).
- [DataListExport](components/data-list-export.md)\
  Columns grouped under a shared header (KlyDataListColumnGroup), and the export of a list to a CSV file or an Excel workbook (KlyDataListExport) that keeps those groups as merged header rows.
- [DataListGrid](components/data-list-grid.md)\
  Grid layout of cards (KlyDataListGrid), layout switch between Table and Grid views (KlyDataListLayoutSwitch, synced with l=table|grid in the URL), compact phone summary rows (DataListRowSummary) with KlyDataListViewToggle, visual row grouping (DataListGroupBy and KlyDataListGroupHeader), hierarchical tree rows (DataListTree), footer totals and column aggregations (DataListSummaries), and a toolbar sort menu (KlyDataListSortMenu).
- [DataListEmpty](components/data-list-empty.md)\
  The empty state of a data list: a localized title and hint, an icon and room for actions.
