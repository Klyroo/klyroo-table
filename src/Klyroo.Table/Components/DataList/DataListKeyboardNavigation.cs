namespace Klyroo.Table;

/// <summary>How the keyboard moves through a <see cref="KlyDataListTable{TItem}"/>. See <see cref="KlyDataListTable{TItem}.KeyboardNavigation"/>.</summary>
public enum DataListKeyboardNavigation
{
    /// <summary>The table is a plain table: Tab goes from control to control, and the toggles of a tree or a detail row take ArrowLeft and ArrowRight. The default.</summary>
    None,

    /// <summary>
    /// The table is an ARIA grid (<c>role="grid"</c>) with one cell in the Tab order: the arrows move from cell to cell, Home and End to the ends of the row (with Ctrl, of the table),
    /// PageUp and PageDown by a screen of rows, and Enter or Space on a cell of a clickable row activates the row. A virtualized table scrolls to a row that is not rendered yet.
    /// </summary>
    Grid,
}
