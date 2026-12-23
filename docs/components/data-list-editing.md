# DataListEditing

A table that works like a spreadsheet: cells or whole rows edited in place (EditMode on KlyDataListTable, Editable on a typed column) with checks and a commit handler, and a row of filter fields under the header (FilterRow).

## Examples

### Edit a cell

EditMode=Cell makes the table an ARIA grid: the arrow keys move between cells, and Enter, F2 or a double click on an editable cell opens its editor, chosen by type: a text field, a number read in the culture of the page, a select of the enum. Enter commits and moves down, Tab and Shift+Tab commit and open the next or previous editable cell, Escape cancels, and leaving the cell commits. ValidateEdit refuses an empty name or a price of zero, and OnCellCommit refuses a stock above 500 bags with Error: the editor stays open, the field is aria-invalid and described by the message, which a live region reads. The value is written to the row (a class with setters) once accepted. CanEdit closes the status of a discontinued product, and cells that cannot change carry aria-readonly. Editing needs an interactive render mode: a static page shows the values.

```razor demo="DataListEditCellsExample"
@* The products of a coffee roaster, edited in place as in a spreadsheet. The name is required and a price must be above zero (ValidateEdit), the handler
   of OnCellCommit refuses a stock the warehouse cannot hold, and a discontinued product keeps its status (CanEdit). Editing needs an interactive render mode. *@
<div class="flex w-full flex-col gap-3" data-testid="list-edit-cells">
    <KlyDataList TItem="Product" Items="_products" Label="Products" UrlKey="cells">
        <KlyDataListTable TItem="Product" Caption="Products, edit a cell in place" EditMode="DataListEditMode.Cell" OnCellCommit="SaveAsync">
            <KlyDataListColumn Property="@(p => p.Sku)" Title="SKU" />
            <KlyDataListColumn Property="@(p => p.Name)" Title="Name" Editable="true"
                               ValidateEdit="@((p, name) => string.IsNullOrWhiteSpace(name) ? "A product needs a name" : null)" />
            <KlyDataListColumn Property="@(p => p.Price)" Title="Price" Format="C2" Align="DataListAlign.End" Editable="true"
                               ValidateEdit="@((p, price) => price <= 0 ? "The price must be above zero" : null)" />
            <KlyDataListColumn Property="@(p => p.Stock)" Title="Stock (bags)" Align="DataListAlign.End" Editable="true" />
            <KlyDataListColumn Property="@(p => p.Status)" Title="Status" Editable="true" CanEdit="@(p => p.Status != ProductStatus.Discontinued)" />
        </KlyDataListTable>
    </KlyDataList>
    <p class="m-0 text-sm text-(--klyroo-text-muted)" data-testid="list-edit-cells-saved">@(_saved ?? "No change saved yet.")</p>
</div>

@code {
    public enum ProductStatus { Draft, OnSale, SoldOut, Discontinued }

    // A class with setters: a committed value is written to the row. A record or init-only members are not, and OnCellCommit replaces the row instead.
    public sealed class Product
    {
        public required string Sku { get; init; }
        public required string Name { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public ProductStatus Status { get; set; }
    }

    private const int WarehouseBags = 500;

    // One list per instance of the page: each visitor edits their own copy.
    private readonly List<Product> _products =
    [
        new() { Sku = "ETH-250", Name = "Ethiopia Yirgacheffe", Price = 12.50m, Stock = 140, Status = ProductStatus.OnSale },
        new() { Sku = "COL-250", Name = "Colombia Huila", Price = 10.90m, Stock = 86, Status = ProductStatus.OnSale },
        new() { Sku = "KEN-250", Name = "Kenya Nyeri", Price = 14.20m, Stock = 0, Status = ProductStatus.SoldOut },
        new() { Sku = "BRA-1000", Name = "Brazil Cerrado, 1 kg", Price = 32.00m, Stock = 45, Status = ProductStatus.OnSale },
        new() { Sku = "GUA-250", Name = "Guatemala Antigua", Price = 11.80m, Stock = 12, Status = ProductStatus.Draft },
        new() { Sku = "SUM-250", Name = "Sumatra Mandheling", Price = 11.40m, Stock = 0, Status = ProductStatus.Discontinued },
    ];

    private string? _saved;

    private Task SaveAsync(DataListCellCommitArgs<Product> change)
    {
        // Save change.Item here. Error refuses the value and keeps the editor open with the message; Cancel drops the change.
        if (change.ColumnKey == "stock" && change.NewValue is int bags && bags > WarehouseBags)
        {
            change.Error = $"The warehouse holds at most {WarehouseBags} bags";
            return Task.CompletedTask;
        }
        _saved = $"Saved {change.Item.Sku}: {change.ColumnKey} {change.OldValue} → {change.NewValue}";
        return Task.CompletedTask;
    }
}
```

### Edit a whole row

EditMode=Row opens every editable cell of a row at once, with Save and Cancel after the last one: a text field, a select for the role, a number for the hours and a check box for Remote. Tab moves between the fields of the row, Enter saves it and Escape cancels it. A refused value (ValidateEdit) keeps the row open with its message, and OnRowCommit receives the old and new values of the row, ChangedKeys listing what changed, before they are written.

```razor demo="DataListEditRowExample"
@* A team roster whose rows edit as a whole: Enter, F2 or a double click on a cell opens every editable cell of its row, with Save and Cancel after the last one.
   Enter saves the row and Escape cancels it. OnRowCommit receives the old and the new values before they are written. *@
<div class="flex w-full flex-col gap-3" data-testid="list-edit-row">
    <KlyDataList TItem="Person" Items="_people" Label="Team" UrlKey="rows">
        <KlyDataListTable TItem="Person" Caption="Team, edit a whole row" EditMode="DataListEditMode.Row" OnRowCommit="SaveAsync">
            <KlyDataListColumn Property="@(p => p.Name)" Title="Name" Editable="true"
                               ValidateEdit="@((p, name) => string.IsNullOrWhiteSpace(name) ? "A person needs a name" : null)" />
            <KlyDataListColumn Property="@(p => p.Role)" Title="Role" Editable="true" />
            <KlyDataListColumn Property="@(p => p.Hours)" Title="Hours a week" Align="DataListAlign.End" Editable="true"
                               ValidateEdit="@((p, hours) => hours is < 1 or > 48 ? "Between 1 and 48 hours" : null)" />
            <KlyDataListColumn Property="@(p => p.Remote)" Title="Remote" Editable="true" />
            <KlyDataListColumn Property="@(p => p.Started)" Title="Started" Format="d" />
        </KlyDataListTable>
    </KlyDataList>
    <p class="m-0 text-sm text-(--klyroo-text-muted)" data-testid="list-edit-row-saved">@(_saved ?? "No row saved yet.")</p>
</div>

@code {
    public enum TeamRole { Designer, Engineer, ProductManager, Support }

    public sealed class Person
    {
        public required string Name { get; set; }
        public TeamRole Role { get; set; }
        public int Hours { get; set; }
        public bool Remote { get; set; }
        public DateOnly Started { get; init; }
    }

    private readonly List<Person> _people =
    [
        new() { Name = "Amara Okafor", Role = TeamRole.Engineer, Hours = 40, Remote = true, Started = new(2023, 4, 3) },
        new() { Name = "Lucas Martin", Role = TeamRole.Designer, Hours = 32, Remote = false, Started = new(2024, 9, 16) },
        new() { Name = "Mei Tanaka", Role = TeamRole.ProductManager, Hours = 40, Remote = false, Started = new(2022, 1, 10) },
        new() { Name = "Jonas Berg", Role = TeamRole.Support, Hours = 24, Remote = true, Started = new(2025, 6, 2) },
    ];

    private string? _saved;

    private Task SaveAsync(DataListRowCommitArgs<Person> change)
    {
        // Save the row here: the values are written to it after the handler, unless it sets Error or Cancel.
        _saved = $"Saved the row of {change.Item.Name}, changed: {string.Join(", ", change.ChangedKeys)}";
        return Task.CompletedTask;
    }
}
```

### Filter from the header

FilterRow=true adds a row of fields under the header, one per column whose key names a filter of the schema: the text field filters by contains after a pause, Enter or leaving it (Escape empties it), the number field is is, and a select picks one country or Yes or No. Each field is named Value for, followed by the column, and a Remove filter button clears it. The fields set the filter rules of the list, so the tags, the URL (row.f.*) and a Provider see the same rules; a typed value replaces the URL rather than adding a history entry, and the list goes back to its first page. A rule the row cannot show, such as Name starts with chosen in the tag of the filter (WithOperators adds starts with and ends with to a text filter), appears as the placeholder of its field. The row is interactive only; a static page keeps the tags.

```razor demo="DataListFilterRowExample"
@using Klyroo.Query

@* The wholesale customers of a roaster, filtered from a row under the header: the name "contains" what is typed (after a pause, Enter or leaving the field),
   the country and the active state pick one value, the orders "are" a number. The fields set the same filter rules as the tags above the table and the URL (row.f.*),
   so the tag of a filter edits it too: the name filter also offers "starts with" and "ends with". The email column has no field (FilterRow="false").
   The row needs an interactive render mode; a static page keeps the tags. *@
<div class="flex w-full flex-col gap-3" data-testid="list-filter-row">
    <KlyDataList TItem="Customer" Schema="Schema" Items="Customers" Label="Customers" UrlKey="row">
        <div class="flex flex-wrap items-center justify-between gap-2">
            <KlyDataListFilterTags ShowClear="true" />
            <KlyDataListResultCount />
        </div>
        <KlyDataListTable Caption="Customers, filtered from the header" FilterRow="true">
            <KlyDataListFieldColumn Field="name" Title="Name" />
            <KlyDataListFieldColumn Field="email" Title="Email" FilterRow="false" />
            <KlyDataListFieldColumn Field="country" Title="Country" />
            <KlyDataListFieldColumn Field="orders" Title="Orders" Align="DataListAlign.End" />
            <KlyDataListFieldColumn Field="active" Title="Active" />
        </KlyDataListTable>
        <KlyDataListPagination />
    </KlyDataList>
</div>

@code {
    public sealed record Customer(int Id, string Name, string Email, string Country, int Orders, bool Active);

    private static readonly DataListSchema<Customer> Schema = DataListSchema.For<Customer>(s => s
        .RowKey(c => c.Id)
        .Field(c => c.Name, f => f.Sortable().Filter(DataListFilter.Text().WithLabel("Name")
            .WithOperators(FilterOperator.Contains, FilterOperator.StartsWith, FilterOperator.EndsWith)))
        .Field(c => c.Email)
        .Field(c => c.Country, f => f.Sortable().Filter(DataListFilter.Option(
            new DataListFilterOption("France", "France"), new DataListFilterOption("Germany", "Germany"),
            new DataListFilterOption("Italy", "Italy"), new DataListFilterOption("Spain", "Spain")).WithLabel("Country")))
        .Field(c => c.Orders, f => f.Sortable().Filter(DataListFilter.Number(min: 0).WithLabel("Orders")))
        .Field(c => c.Active, f => f.Filter(DataListFilter.Boolean().WithLabel("Active")))
        .DefaultSort(c => c.Name)
        .DefaultPageSize(10));

    private static readonly Customer[] Customers =
    [
        new(1, "Café Lumière", "orders@cafelumiere.fr", "France", 42, true),
        new(2, "Kaffeehaus Morgen", "einkauf@morgen.de", "Germany", 17, true),
        new(3, "Bar Centrale", "ordini@barcentrale.it", "Italy", 8, false),
        new(4, "Tostadores del Sur", "pedidos@tostadores.es", "Spain", 23, true),
        new(5, "Le Petit Torréfacteur", "contact@petittorre.fr", "France", 5, true),
        new(6, "Rösterei am Hafen", "hallo@roesterei-hafen.de", "Germany", 31, true),
        new(7, "Caffè Aurora", "info@caffeaurora.it", "Italy", 12, true),
        new(8, "Café de la Gare", "gare@cafedelagare.fr", "France", 0, false),
        new(9, "Grano Café", "hola@granocafe.es", "Spain", 9, true),
        new(10, "Bäckerei Sonnenschein", "backstube@sonnenschein.de", "Germany", 14, false),
        new(11, "Torrefazione Monti", "vendite@monti.it", "Italy", 27, true),
        new(12, "Café des Arts", "arts@cafedesarts.fr", "France", 19, true),
        new(13, "La Tostadora Café", "tienda@latostadora.es", "Spain", 3, false),
        new(14, "Espresso Nord Café", "nord@espressonord.de", "Germany", 11, true),
    ];
}
```

## API

### `KlyDataListTable<TItem>`

The table of the list: KlyDataListColumnBase`1 children define the columns, and the table adds sorting, selection, row actions, pinned and resizable columns, grouping, a tree, summary footers, virtualization and the compact summary rows of a phone. Without columns it shows one per field of the schema.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `AriaLabel` | `string` |  | The accessible name of the table when there is no Caption . |
| `Caption` | `string` |  | Names the table for assistive technologies (visually hidden), and the scrolling region around it. Without it, the AriaLabel of the table, then the label of the list, then the localized "Results". |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `EditMode` | `DataListEditMode` | `DataListEditMode.None` | Edits the cells of the columns that allow it ( Editable ) in place ( None by default). The table becomes an ARIA grid with the keys of Grid . On an editable cell, Enter, F2 or a double click opens the editor and moves the focus into it. In Cell mode Enter commits and moves down, Tab and Shift+Tab commit and open the next or previous editable cell, Escape cancels, and moving the focus out of the cell commits. In Row mode every editable cell of the row opens; Enter or Save commits the row, Escape or Cancel drops it. A value is checked by its column ( ValidateEdit , ValidateEditAsync ), then by OnCellCommit or OnRowCommit ; a refused value keeps its editor open with the message, tied to the field by aria-invalid and aria-describedby . Cells that cannot be edited say so with aria-readonly . Interactive only. Values: `None`, `Cell`, `Row`. |
| `EmptyState` | `DataListEmptyState` |  | Declarative configuration for the unfiltered empty state (icon, title, description, and an optional first-use Action ). When search or filters are active, the filtered empty state is still displayed instead and the first-use action is omitted. |
| `FilterRow` | `bool` | `false` | Adds a row of filter fields under the header ( false by default): under each column whose key names a filter of the schema, a field bound to the rule of that filter (text "contains" with the search delay of SearchDebounce , a number, a date, yes/no, one option), named "Value for {column}", and a button that takes the filter off. The rules are the ones of the filter tags, the popover editors and the URL: a rule with another operator shows as the placeholder of its field. Every change goes back to the first page and replaces the URL. A column opts out with FilterRow or draws its own field with FilterTemplate . Interactive only, and not in the summary view. |
| `GroupBy` | `DataListGroupBy<TItem>` |  | Optional visual grouping of the loaded rows under collapsible KlyDataListGroupHeader`1 headers with per-group selection checkboxes. Ignored when Tree is set. |
| `HeaderMenu` | `bool` | `false` | Adds a dropdown menu button to each column header in interactive mode with quick actions to sort ascending/descending, stop sorting, pin/unpin, or hide the column. Individual columns can override this via HeaderMenu . |
| `ItemSize` | `Single?` |  | Height in pixels of one row when Virtualize is on. Without it, follows DataListDensity (36, 44 or 60 px). |
| `KeyboardNavigation` | `DataListKeyboardNavigation` | `DataListKeyboardNavigation.None` | How the keyboard moves through the table ( None by default). Grid makes it an ARIA grid with one cell in the Tab order (a roving tabindex): the arrows move from cell to cell, Home and End go to the ends of the row and, with Ctrl, of the table, PageUp and PageDown move by a screen of rows, and Enter or Space on a cell of a row with OnRowClick activates it. With Virtualize , a row that is not rendered yet is scrolled to and focused once it is. Keys typed in a field, a menu or a column resize handle are left alone, and the toggles of a Tree or a detail row keep ArrowLeft and ArrowRight. Controls inside a cell stay in the Tab order. Interactive only; the summary view ( RowSummary ) is a list, not a grid. Values: `None`, `Grid`. |
| `OverscanCount` | `int` | `3` | Extra rows rendered above and below the viewport when Virtualize is on (3 by default). |
| `Resizable` | `bool` | `false` | Puts a resize handle (a vertical separator) on the end edge of the header of each Resizable column (false by default): drag it, or focus it and press ArrowLeft and ArrowRight (16 px, 64 with Shift; in right-to-left text the arrow that points away from the start edge grows the column), Home and End for the limits, Delete or a double click for the declared width. The browser changes the width while the gesture runs and reports it once; the list keeps it in its column preferences ( PreferencesKey ). Interactive only: a static render has no handle but still applies a saved width. |
| `RowActions` | `IReadOnlyList<DataListRowAction<TItem>>` |  | The actions of each row: a last column with buttons up to RowActionsMaxVisible , then a menu, and below the md breakpoint one button that opens a sheet ( KlyDataListRowActions`1 ). Interactive only, except the actions that are links. |
| `RowActionsMaxVisible` | `int` | `3` | How many row actions show as buttons on a wide screen (3 by default); 0 keeps a single "Actions for ..." button per row. |
| `RowAttributes` | `Func<TItem, IReadOnlyDictionary<string, object>>` |  | Attributes added to the &lt;tr> of each item ( data-id , title , aria-* ). class and data-slot are ignored (use RowClass ), and so are the row's own event attributes. It runs on every render of the row: keep it cheap. |
| `RowClass` | `Func<TItem, string>` |  | Classes added to the row for each item (a muted style for an archived row). It runs on every render of the row: keep it cheap. CellClass does the same for one cell. |
| `RowHref` | `Func<TItem, string>` |  | The address a row leads to. A row whose address is not empty gets a link that covers the row (an empty link named "Open {row label}", stretched over the row with CSS), so the whole row opens the page, the link is reachable with Tab and activated with Enter, and it works in a static render. Links, buttons, boxes and fields inside the row stay on top and keep their own clicks. A row with a link covers its text: the text of such a row cannot be selected with the mouse. Rows with an address are not activated through OnRowClick (the link is), except that OnRowClick is also raised when the link is clicked with the pointer or Enter. The address is written as given: do not pass text a user typed without checking its scheme. The link goes in the first column that is not pinned, and a pinned cell that floats above it (from sm up, after the link) does not take the row click. |
| `RowSummary` | `DataListRowSummary<TItem>` |  | Optional compact summary-row presentation (leading tile, title, status, details joined with · , selection checkbox and row actions), active automatically below the md breakpoint when AutoPhone is true , when DefaultActive is true , or when toggled with KlyDataListViewToggle`1 . |
| `ShowProgressLine` | `bool` | `true` | Draws a subtle top progress indicator while the rows on screen are being refreshed or replaced ( true by default). |
| `Summaries` | `DataListSummaries<TItem>` |  | Optional footer summary ( &lt;tfoot> ) configuration: target DataListSummaryScope (s) ( Filtered , Page , Selection ), custom row label, and optional ResolveAsync delegate for remote or asynchronous totals. When null , a single Filtered summary row is still rendered automatically whenever any column declares a summary. |
| `Tree` | `DataListTree<TItem>` |  | Optional hierarchical tree configuration: expands and collapses nested child rows with a chevron button (click, Enter/Space, or ArrowRight/ArrowLeft) and visual tree rail connectors. Disables RowSummary and GroupBy when set. |
| `Ui` | `DataListUi` |  | Per-instance classes for each slot. |
| `Virtualize` | `bool` | `false` | Renders only the rows around the scroll viewport with Blazor's Virtualize , using tr spacers, a sticky header and fixed single-line row heights matching DataListDensity (36 px compact, 44 px default, 60 px comfortable). Meant for None and Cursor lists with many loaded rows. Interactive only: static renders and prerenders draw regular rows without virtualization. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnCellCommit` | `EventCallback<DataListCellCommitArgs<TItem>>` | Raised when an edited cell commits a new value ( Cell ), before the value is written to the row: cancel it or refuse it with a message. |
| `OnRowActionError` | `EventCallback<DataListRowActionFailure<TItem>>` | Raised when a row action threw or reported a failure. |
| `OnRowClick` | `EventCallback<DataListRowClickArgs<TItem>>` | Raised when the user activates a row: a click anywhere on it that did not land on a link, button, box, field or other control inside the row (the padding of the selection, detail and actions cells counts as inside, and so does anything marked data-row-ignore ; a click that ends a text selection is ignored too), or Enter or Space while the row itself has the focus. The browser decides this, so an ignored click costs no round trip. The row is then reachable with Tab, but it has no role: a screen reader announces its cells, not an action. RowHref is the accessible way to open a row, and the click is best kept as a shortcut for it. The event carries the row and the modifier keys (for Ctrl or Shift to open in another way). Interactive only: a static render has no row click; use RowHref . |
| `OnRowCommit` | `EventCallback<DataListRowCommitArgs<TItem>>` | Raised when an edited row commits changed values ( Row ), before they are written to the row: cancel them or refuse them with a message. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `DetailTemplate` | `RenderFragment<TItem>` | What to show under a row when it is expanded: a full-width row (master-detail) with this content. Each row gets a first column with a button ( aria-expanded , named "Show details for {row label}") that opens and closes it; the state is the row expansion state of the list ( Int32) and Int32) , by row key, so give the schema a RowKey to keep a row open across reloads). Interactive only (a static render draws the button disabled and no detail). Not supported with Virtualize (its rows need one fixed height, a detail row has none: the detail is switched off), with Tree (which uses the same expansion state for child rows), and not drawn in the compact summary view. |
| `Empty` | `RenderFragment<DataListContext<TItem>>` | Shown when the list has no rows. It receives the list, whose IsFiltered tells "nothing matches" from "nothing exists". Without it, EmptyState or KlyDataListEmpty . |
| `ChildContent` | `RenderFragment` | The columns: KlyDataListColumnBase`1 components. Without any, the table shows one column per field of the schema. |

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
