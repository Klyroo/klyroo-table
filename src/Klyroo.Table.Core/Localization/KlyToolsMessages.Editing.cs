namespace Klyroo.Table;

public sealed partial record KlyToolsMessages
{
    /// <summary>The button that commits an edited row (<c>EditMode="Row"</c>).</summary>
    public string EditSave { get; init; } = "Save";

    /// <summary>The button that closes an edited row without its changes (<c>EditMode="Row"</c>).</summary>
    public string EditCancel { get; init; } = "Cancel";

    /// <summary>Shown under a cell editor whose text is not a value of its column (a number field holding letters, an empty field for a value that cannot be empty).</summary>
    public string EditInvalidValue { get; init; } = "Enter a valid value";
}
