using Microsoft.AspNetCore.Components;

namespace Klyroo.Table;

/// <summary>How the cells of a <see cref="KlyDataListTable{TItem}"/> are edited (<see cref="KlyDataListTable{TItem}.EditMode"/>).</summary>
public enum DataListEditMode
{
    /// <summary>The cells are read only (the default).</summary>
    None,

    /// <summary>One cell at a time: Enter, F2 or a double click opens its editor, Enter or Tab commits it (<see cref="KlyDataListTable{TItem}.OnCellCommit"/>) and Escape cancels it.</summary>
    Cell,

    /// <summary>A whole row at a time: every editable cell of the row opens, Enter or Save commits them together (<see cref="KlyDataListTable{TItem}.OnRowCommit"/>) and Escape or Cancel drops them.</summary>
    Row,
}

/// <summary>
/// A cell about to take a new value (<see cref="KlyDataListTable{TItem}.OnCellCommit"/>). The value is checked (<c>Validate</c>, <c>ValidateAsync</c> of the column) before this is raised.
/// Set <see cref="Cancel"/> to drop the change and close the editor, or <see cref="Error"/> to refuse it with a message and keep the editor open. Otherwise, once the handler returns, the value
/// is written to the row when the <c>Property</c> of the column is a member with a setter; for a read-only member (a record) write the row yourself, with
/// <see cref="DataListContext{TItem}.UpdateRow"/> for instance.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListCellCommitArgs<TItem>
{
    internal DataListCellCommitArgs(DataListContext<TItem> list, TItem item, string columnKey, object? oldValue, object? newValue)
    {
        List = list;
        Item = item;
        ColumnKey = columnKey;
        OldValue = oldValue;
        NewValue = newValue;
    }

    /// <summary>The list.</summary>
    public DataListContext<TItem> List { get; }

    /// <summary>The row.</summary>
    public TItem Item { get; }

    /// <summary>The key of the column.</summary>
    public string ColumnKey { get; }

    /// <summary>The value the cell had.</summary>
    public object? OldValue { get; }

    /// <summary>The value the user entered.</summary>
    public object? NewValue { get; }

    /// <summary>Drops the change: the editor closes and the row keeps its value.</summary>
    public bool Cancel { get; set; }

    /// <summary>Refuses the change with this message: the editor stays open and shows it.</summary>
    public string? Error { get; set; }
}

/// <summary>
/// A row about to take the values of its editors (<see cref="KlyDataListTable{TItem}.OnRowCommit"/>, <see cref="DataListEditMode.Row"/>). Each value was checked by its column first.
/// <see cref="Cancel"/> drops the changes, <see cref="Error"/> refuses them and keeps the row open; otherwise the values are written like those of <see cref="DataListCellCommitArgs{TItem}"/>.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public sealed class DataListRowCommitArgs<TItem>
{
    internal DataListRowCommitArgs(DataListContext<TItem> list, TItem item, IReadOnlyDictionary<string, object?> oldValues, IReadOnlyDictionary<string, object?> newValues)
    {
        List = list;
        Item = item;
        OldValues = oldValues;
        NewValues = newValues;
    }

    /// <summary>The list.</summary>
    public DataListContext<TItem> List { get; }

    /// <summary>The row.</summary>
    public TItem Item { get; }

    /// <summary>The values the editable cells had, by column key.</summary>
    public IReadOnlyDictionary<string, object?> OldValues { get; }

    /// <summary>The values the user entered, by column key (every editable cell, changed or not).</summary>
    public IReadOnlyDictionary<string, object?> NewValues { get; }

    /// <summary>The keys of the columns whose value changed.</summary>
    public IEnumerable<string> ChangedKeys => NewValues.Keys.Where(k => !Equals(OldValues.GetValueOrDefault(k), NewValues[k]));

    /// <summary>Drops the changes: the row closes and keeps its values.</summary>
    public bool Cancel { get; set; }

    /// <summary>Refuses the changes with this message: the row stays open and shows it.</summary>
    public string? Error { get; set; }
}

/// <summary>
/// What the <c>EditTemplate</c> of a <see cref="KlyDataListColumn{TItem, TValue}"/> gets to draw the editor of a cell. Spread <see cref="Attributes"/> on the field: they carry its id, its accessible
/// name and, after a refused value, <c>aria-invalid</c> and <c>aria-describedby</c> pointing at the message. The keys (Enter, Tab, Escape) are handled by the table.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
/// <typeparam name="TValue">The type of the value of the column.</typeparam>
public sealed class DataListCellEditor<TItem, TValue>
{
    private readonly DataListEditCell<TItem> _cell;

    internal DataListCellEditor(DataListEditCell<TItem> cell) => _cell = cell;

    /// <summary>The row.</summary>
    public TItem Item => _cell.Item;

    /// <summary>The value being edited.</summary>
    public TValue? Value => _cell.Draft is TValue value ? value : default;

    /// <summary>Sets the value being edited (it is checked and written when the cell commits).</summary>
    public EventCallback<TValue?> ValueChanged => EventCallback.Factory.Create<TValue?>(_cell.Host, value => _cell.SetDraft(value));

    /// <summary>The message of a refused value, or <see langword="null"/>.</summary>
    public string? Error => _cell.Error;

    /// <summary>The id of the field, its accessible name, and the invalid state with the id of its message.</summary>
    public IReadOnlyDictionary<string, object> Attributes => _cell.FieldAttributes;

    /// <summary>Commits the cell (or the row in <see cref="DataListEditMode.Row"/>).</summary>
    public Task CommitAsync() => _cell.CommitAsync();

    /// <summary>Closes the editor without a change.</summary>
    public void Cancel() => _cell.Cancel();
}

/// <summary>Payload of the <c>klycelledit</c> browser event: what a key or a double click asks of an editable cell.</summary>
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public sealed class KlyCellEditEventArgs : EventArgs
{
    /// <summary><c>start</c>, <c>commit</c> or <c>cancel</c>.</summary>
    public string? Action { get; set; }
}

/// <summary>The editor of one cell: the value being edited, its message and the ids that tie them together.</summary>
internal sealed class DataListEditCell<TItem>
{
    private readonly Func<Task> _commit;
    private readonly Action _cancel;
    private readonly Action _changed;

    internal DataListEditCell(IHandleEvent host, TItem item, string key, string label, string id, object? original, Func<Task> commit, Action cancel, Action changed)
    {
        Host = host;
        Item = item;
        Key = key;
        Label = label;
        Id = id;
        Original = original;
        Draft = original;
        _commit = commit;
        _cancel = cancel;
        _changed = changed;
    }

    public IHandleEvent Host { get; }
    public TItem Item { get; }
    public string Key { get; }
    public string Label { get; }
    public string Id { get; }
    public string ErrorId => Id + "-error";
    public object? Original { get; }
    public object? Draft { get; private set; }

    /// <summary>The text a default editor could not read as a value (a number that is not one): the cell cannot commit while it is set.</summary>
    public string? Unreadable { get; private set; }

    public string? Error { get; set; }

    public IReadOnlyDictionary<string, object> FieldAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object> { ["id"] = Id, ["aria-label"] = Label, ["data-kly-edit-field"] = "" };
            if (Error is not null)
            {
                attributes["aria-invalid"] = "true";
                attributes["aria-describedby"] = ErrorId;
            }
            return attributes;
        }
    }

    public void SetDraft(object? value)
    {
        Draft = value;
        Unreadable = null;
        _changed();
    }

    public void SetUnreadable(string text)
    {
        Unreadable = text;
        _changed();
    }

    public Task CommitAsync() => _commit();

    public void Cancel() => _cancel();
}
