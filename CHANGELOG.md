# Changelog

All notable changes to this project are documented in this file. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `Klyroo.Table.Maui` (source only for now): native .NET MAUI controls (no WebView) for every data list component, `KlyDataList<TItem>` and its parts, over the same engine as the Blazor ones.
- `KlyDataListTable.KeyboardNavigation="Grid"` (`DataListKeyboardNavigation`, opt-in): the table becomes an ARIA grid (`role="grid"`) with a roving tabindex; the arrows move from cell to cell, Home and End go to the ends of the row and, with Ctrl, of the table, PageUp and PageDown move by a screen of rows, and Enter or Space on a cell activates a clickable row. With `Virtualize`, a row that is not rendered yet is scrolled to and focused once it is. Fields, menus, resize handles and the toggles of trees and detail rows keep their keys; controls inside a cell stay in the Tab order.

### Changed

- `DataListController`, `IDataListQueryExecutor` and its default, `DataListSelection`, `DataListDates`, `FilterDraftScope` and the message tables moved from `Klyroo.Table` into `Klyroo.Table.Core` so the native controls share them. The namespace is unchanged, so source that uses them still compiles; an assembly built against the earlier `Klyroo.Table` must be rebuilt.

### Fixed

- `Klyroo.Table.Maui`: the `SelectedKeys` of a `DataListActionContext` follow the order the rows were ticked, like its `SelectedItems` and like the Blazor list; they came from a set, in no defined order.
- A table wider than its box shows an edge shadow on the side where columns are out of view, and none at the start of the scroll.
- The FAQ headings set only the identifiers in code.
- A summary footer cell no longer throws for a format the number or type rejects: whole numbers are formatted as integers (so `Format="D6"` and `"X"` work on a minimum, a maximum or a custom `SummaryValue`), and a format that still fails gives the default text in the invariant culture. A `Count` summary is a number of rows, so the column `Format` (a date format, say) no longer applies to it; only `SummaryFormat` does. An empty `SummaryFormat` counts as unset on every kind of column.
- Two group values that print the same (entities without `ToString`, or a custom comparer) no longer share a `DataListGroup.Key`: the later one gets an ordinal (`~2`), which keeps the Blazor `@key` unique and the collapsed state apart.
- CSV export: a field or column declared `object` is checked by the type of each value again (a number is not escaped, a string is); typed fields keep the declared-type rule.
- A tree whose data lists a row among its own descendants (`a.Children` holds `b`, `b.Children` holds `a`) no longer recurses until the process dies of a stack overflow when the schema has no `RowKey`: the repeated ancestor is left out at that place.
- Remote filter counts: counts asked for before the search changed are no longer written into the counts of the new search when they arrive after another count request has started.
- Cursor paging ("load more"): appending a page reads the key of the new rows only, instead of every row already loaded, so the cost of a page no longer grows with the rows on screen.
- Cursor paging ("load more"): appending a page no longer copies every row already loaded into a new list. The pages appended one after the other share one store and each result sees the rows up to its own count, so an earlier `Result` keeps exactly the rows it had. Measured with 50-row pages: at 100,000 rows a page allocated 771 KiB and now 9 KiB, and the 2,000 pages allocated 785 MiB in all, now 23 MiB.
- `KlyDataListColumn`: a `Property` that is a chain of members (`e => e.Department.Name`) is compiled once per chain for the app, not at every render of the parent. A lambda in markup is a new expression object at each render, so each one compiled the reader and the null check of every column again. Measured on a loaded machine for 8 columns: 21 to 40 ms and 75 KiB per render before, 0.5 to 0.7 ms and 7 KiB after (building the expression trees, which the markup does anyway, included). Any other expression (a call, a captured variable) is compiled as before.
- A typed column whose path meets a null (`t => t.Owner!.Name` on a row without an owner) reads an empty cell by testing the path first, instead of catching one `NullReferenceException` per row in every render, summary and export.
- Large lists: ticking a row, expanding a tree row or any other render that keeps the same result no longer runs the in-memory query again for the footer, recomputes the footer summaries, rebuilds the tree or rebuilds the row keys. They are computed once per result and column set.
- A virtualized table with summary rows counts them in `aria-rowcount`, and each footer row carries its `aria-rowindex` after the last row of data, so a screen reader announces the right number of rows and the position of a total.
- `SelectedItems`, the rows a bulk action receives and its `SelectedKeys` come in the order the rows were ticked, as documented. Before, a row ticked after another was unticked could take that row's place.
- A `Sum` or `Average` summary past the largest decimal (about 7.9e28) no longer throws an `OverflowException` while the footer renders: a sum no decimal holds is left empty (as a `double` summary that does not fit already was), and an average that fits is still shown.
- Grid layout: a card is built again only for a new result, a change of the columns or of the selection column, or a render of the page, not for every render of the grid (a ticked box, a loading flag), like the rows of the table.
- Ticking a row renders only what shows the selection (the boxes, the select-all box, the selection bar, the export menu, the group headers, a footer of the selection): the table, the grid, the pagination, the search, the filters and the other parts of the library no longer render for it. A part that derives from `DataListPartBase` still renders on a change of the selection, and `DataListContext.Changed` is still raised for it.
- Grouping: the groups are ordered with the label of each group made once, instead of formatting both labels at every comparison of the sort.
- A data list asks the `ILoggerFactory` for its logger once, instead of at every load, count and remote option request.

### Changed

- The ecosystem table of the README describes Klyroo.Display by what it keeps (code highlighting, secret and file list components, media player controls and file preview), since its read-only display blocks are typed components of Klyroo.UI.
- **Breaking:** the column component is split by what the cell shows, so no value is typed as `object`. `KlyDataListColumn<TItem>` is replaced by `KlyDataListColumn<TItem, TValue>` (a typed `Property` expression, `SummaryValue` returning `TValue`; the row type comes from the list and the value type from the expression, so markup writes `<KlyDataListColumn Property="@(o => o.Total)" />`), `KlyDataListFieldColumn<TItem>` (`Field`, a key of the schema) and `KlyDataListTemplateColumn<TItem>` (`Template`, with a `Key` to sort, export and summarize). All derive from `KlyDataListColumnBase<TItem>`, which keeps the shared parameters (pinning, widths, format, alignment, visibility, header menu, summaries); `DataListContext<TItem>.Columns` is a list of it.
- **Breaking:** `DataListGroupBy<TItem>` is an abstract base created with `DataListGroupBy<T>.By(key, order, comparer)` or `.ByField(fieldKey)`, or with `new DataListGroupBy<T, TKey>(key) { ... }`. The `Key` and `Field` properties are gone. `DataListGroup<TItem>` is the abstract group, and `DataListGroup<TItem, TKey>` carries `Value` as a `TKey`; `Label`, `LabelTemplate`, `Summary`, `SummaryTemplate` and `DefaultCollapsed` of a typed grouping receive it. Groups of a key that is an enum, a number or a date order by value (before, by the text of the value when the type was not the same on both sides).
- **Breaking:** summaries no longer pass `object`. `DataListSummaries<T>.ResolveAsync` returns `IReadOnlyDictionary<string, DataListSummaryValue>`, and `DataListSummaryCellContext.Value` is a `DataListSummaryValue`: a struct that holds a number (formatted by the column) or a text, converted implicitly from `decimal`, integers and `string`. A summary over text or dates adds up to 0 (`Sum`) or nothing (`Average`): only numeric values add up, where a numeric string used to be summed.
- **Breaking:** `DataListCsvOptions.NewLine` is a `DataListCsvNewLine` (`CrLf`, the default, `Lf` or `Cr`) instead of a text: `NewLine = "\n"` is `NewLine = DataListCsvNewLine.Lf`. The file is the same.
- The data list passes `KlyPlacement`, `ButtonType` and `InputType` values to the Klyroo.UI components it uses, which take enums for them now.
- The table reads fields through `DataListSchema<T>.FormatField`, `TryReadNumber` and `CompareField` of Klyroo.Query (which no longer has `ReadField`), and the CSV export decides the formula guard from the type of the column, not from a boxed value.
- The Tailwind integration now reaches apps: `buildTransitive/Klyroo.Table.targets` was not packed (and its old name, `Klyroo.UI.Tools.targets`, is not one NuGet imports), and it copied the class list under a name the Klyroo.UI Tailwind entry does not import. With `KlyrooTailwind` on, the table classes are now generated with no manual step, and `KLYTOOLS001` warns a project that references the package without Tailwind.
- The filter editor names the type of the Klyroo.UI inputs it binds (`KlyInputNumber<decimal?>`, `KlySlider<double>`, `KlyInputDate<DateOnly?>`), which are generic since Klyroo.UI binds to the type of the model property: a `ValueChanged` that is a method group cannot be typed by inference. Nothing changes for the data list.
- The prerender persistence of a data list is counted as sent, with the escaping and the two base64 encodings Blazor adds, and draws on the budget every Klyroo library of the page shares (`KlyrooOptions.PersistedStateMaxBytes`, 28 KB). Before, the lists of a page counted raw JSON against their own 8 KB budget, so a page with a dashboard could pass SignalR's 32 KB message limit and fail to start its circuit. `PersistMaxBytes` now counts sent bytes (24 KB by default), and `PersistPageMaxBytes` is removed. Column preferences handed over by the prerender count in the same budget.

### Fixed

- CSV export: only numbers, `DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, `Guid` and `bool` skip the formula guard (before, any `IFormattable`, enums and custom types included); a column with a template exports the `Format`-formatted value of its `Property`, or of the schema field its `Key` names; `KlyDataListExport.MaxRows` (100,000) refuses a bigger export with a message and a `DataListExportTooLargeException`; and the file reaches the browser as a `DotNetStreamReference` instead of one string (`klyroo-table-download.js` now exports `downloadStream`).
- The row click is decided in the browser: only a real activation of a row (not a click on a control inside it, nor in the padding of the selection, detail and actions cells, nor a key typed in a field) is sent to .NET, through one custom event `klyrowactivate` that replaces `klyrowclick` and `klyrowkey`. `KlyRowEventArgs.Ignore` is removed. `Klyroo.Table.lib.module.js` guards the event registration so that loading the module twice does not throw, and now carries a header saying it is maintained by hand; tests for it run with `node --test tests/js/*.test.mjs`.
- A detail row opened in a table whose schema has no `RowKey` (or whose keys repeat) no longer shows up open on another row after a page, sort or filter change: the open state kept by place on the page is dropped when new rows arrive, while the state kept by row key stays.
- A plain click on a sort column that is in a multi-column sort but not first makes it the only sort, ascending. Before, its next step could leave a sort on neither column.

### Added

- A documentation site at https://klyroo.github.io/klyroo-table/, built from `README.md` and `docs/` and published by `.github/workflows/docs.yml` (the build is `docs-site/` of klyroo-stack). `docs/site.yml` sets the title, tagline, install command, NuGet packages, order of the pages and accent color; the Markdown files themselves are read as they are.
- Guide: edit a row through a row action that opens a Klyroo.Form drawer or a Klyroo.UI modal and updates the list with `UpdateRow` or `RefreshAsync`, with the table staying read-only.
- CSV export: `KlyDataListExport` is a button (a menu with this page, the selection and every result when several apply) that downloads the visible columns in the user's order, formatted with their `Format` and the culture of the page. `DataListCsv` and `DataListCsvOptions` (in `Klyroo.Table.Core`) write RFC 4180 CSV with a `;` delimiter for decimal-comma cultures, a UTF-8 byte order mark (on by default, `Utf8Bom = false` turns it off), and an apostrophe in front of text cells that start with `=`, `+`, `-`, `@`, a tab or a carriage return. `LoadAll` exports every result of a provider or queryable list, `OnExport` receives the file instead of the browser download (for MAUI or an upload), and `DataListContext` gains `ExportRows`, `ExportHeaders`, `ToCsv`, `ExportCsv` and `HoldsAllRows`. New `klyroo-table-download.js` module.
- Master-detail: `KlyDataListTable.DetailTemplate` draws a full-width detail row under each row, opened by a button in a new first column (`aria-expanded`, `aria-controls`, an accessible name with the row label, ArrowRight and ArrowLeft). It uses the existing row expansion state (`DataListContext.IsRowExpanded`, `SetRowExpanded`, `ExpandAll`, `CollapseAll`, `ExpandedKeys`), which now works without a `Tree`, and `DataListContext.HasDetail` says whether a table has one. Not supported with `Virtualize` or `Tree` (the detail is ignored).
- Multi-column sort in the table: Shift+click on a sortable header appends the column to the sort, cycles it ascending, descending and out while keeping the other sorts, and a plain click keeps one sort as before. Headers show the place of each column (1, 2, 3) while several sorts are active, `aria-sort` stays on the first, and `KlyDataListSortMenu` gains `Multiple` (automatic by default) to edit the list: reverse, move, remove and add. New `DataListContext` methods `NextSort(state, key, append)`, `AddSort`, `RemoveSort`, `ReverseSort`, `MoveSort` and `SortIndex`; `SortDescending(key)` now reads any position of the sort, not only the first.
- Row hooks on `KlyDataListTable`: `RowHref` (an accessible link stretched over the row, also in a static render, with the controls inside the row kept above it), `OnRowClick` (a `DataListRowClickArgs<TItem>` with the row and the modifier keys; Enter and Space activate a focused row, and clicks on controls inside the row or that end a text selection are ignored), `RowClass` and `RowAttributes`, plus `CellClass` on `KlyDataListColumn`. The click filter runs in the browser through two new custom events (`klyrowclick`, `klyrowkey`) that `Klyroo.Table.lib.module.js` registers.
- Remembered filters: `KlyDataList` now honors `DataListFilter.WithPersist()`. A change of such a filter is stored in `localStorage` (key scoped by row type, `PersistKey` or `UrlKey` and filter key, value in the URL form of `DataListStateQuery`) through the new `klyroo-table-storage.js` module; clearing the filter removes the entry, and the first interactive render, like any later navigation to the page whose address does not name a marked filter (a menu link, Back), restores its value, then writes it to the address. A filter cleared in the list stays cleared. Static renders and prerenders never touch storage, and every storage call is guarded.
- Tests for the summary scopes (`Filtered`, `Page`, `Selection`), the default sticky position of the selection bar and `DataListController.PagesLoaded` across appends, refreshes, new loads and failed appends.

## [0.1.0-preview.2]

### Changed

- Dedicated 256x256 NuGet package icon (`#06b6d4` Klyroo.Table cyan accent) and `.NET 10` + `.NET 11` multi-targeting (`net10.0;net11.0`).

## [0.1.0-preview.1] - 2026-11-24

### Added

- `KlyDataList<TItem>` data list that loads rows from in-memory `Items`, a database `Queryable` run by a replaceable `IDataListQueryExecutor`, or an asynchronous `Provider`, and keeps search, filters, sort, page, page size and layout in the query string.
- Composable parts for the list: table, card grid, search, refresh, result count, filter tags, add and clear filter buttons, filter panel, sort menu, layout switch, column panel, error and empty states, numbered pagination and a cursor-based infinite loader.
- Table features: sortable columns with a header menu, pinned and resizable columns with saved preferences, virtualized rows, collapsible row groups, footer summaries (sum, average, count, min, max), compact summary rows for phones and per-column templates.
- Selection with a bulk action bar that can target every result of a query, per-row actions with confirmation dialogs and a toolbar actions menu.
- `DataListTree<TItem>` in `Klyroo.Table.Core`: a UI-free, NativeAOT-compatible tree model that flattens rows carrying their children into nodes with depth and rail information, with expansion and selection settings for the table.
- Prerender hand-over (`ResultJson`) so an interactive list adopts the result of its prerender, and a time zone aware render for date filters in static, prerendered and interactive modes.
- Twelve message tables (English and French reviewed), per-instance and global theming through `DataListUi` and `KlyrooTableOptions`, and `AddKlyrooTable()` registration.

[Unreleased]: https://github.com/klyroo/klyroo-table/compare/v0.1.0-preview.1...HEAD
[0.1.0-preview.1]: https://github.com/klyroo/klyroo-table/releases/tag/v0.1.0-preview.1
