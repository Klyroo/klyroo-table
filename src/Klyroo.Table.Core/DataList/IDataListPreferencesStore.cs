using System.Text.Json.Serialization;

namespace Klyroo.Table;

/// <summary>
/// Where a data list keeps the choices of the user for its columns and views, by the <c>PreferencesKey</c> of the list. Without one the list keeps them in the browser (a cookie, or
/// <c>localStorage</c> in a Blazor Hybrid web view). Register your own to keep them with the account of the user, so they follow from one device to another
/// (<c>services.AddScoped&lt;IDataListPreferencesStore, MyStore&gt;()</c>), or give one to a single list with its <c>PreferencesStore</c> parameter.
/// </summary>
/// <remarks>
/// The store knows the user: the list only gives its key. An exception of either method is logged and the list goes on with what it has. The preferences come from the user, so treat them as data:
/// the list ignores the keys of columns it does not have and brings the widths into the limits of the columns.
/// </remarks>
public interface IDataListPreferencesStore
{
    /// <summary>
    /// The preferences saved for a list, or <see langword="null"/> when there are none. A list asks once, before it loads its rows, so that they never show up in other columns: answer fast.
    /// A static render and a prerender ask too, and a prerender hands the answer to the interactive render.
    /// </summary>
    /// <param name="key">The <c>PreferencesKey</c> of the list, with every character other than letters, digits, <c>_</c> and <c>-</c> replaced by <c>_</c> (64 characters at most).</param>
    /// <param name="cancellationToken">Cancelled when the list goes away.</param>
    ValueTask<DataListPreferences?> LoadAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the preferences of a list, replacing the ones it had. The list calls it half a second after the last change of the user, once at a time and always with the latest preferences; it does not wait for the
    /// answer to show the change. Preferences that are empty (<see cref="DataListPreferences.IsEmpty"/>) mean the user went back to the defaults: the entry can be deleted.
    /// </summary>
    /// <param name="key">The key given to <see cref="LoadAsync"/>.</param>
    /// <param name="preferences">Every preference of the list, not only what changed.</param>
    /// <param name="cancellationToken">Cancelled when newer preferences replace these.</param>
    ValueTask SaveAsync(string key, DataListPreferences preferences, CancellationToken cancellationToken);
}

/// <summary>
/// What a user changed in the columns and views of a data list, as an <see cref="IDataListPreferencesStore"/> keeps it. It holds only the differences with what the page declares, so a column added later shows up.
/// It has a plain JSON form with <c>System.Text.Json</c>, with or without source generation.
/// </summary>
public sealed class DataListPreferences
{
    /// <summary>Creates preferences that change nothing.</summary>
    public DataListPreferences() { }

    /// <summary>The keys of the columns in the order of the user; empty for the order of the page.</summary>
    public IReadOnlyList<string> ColumnOrder { get; init; } = [];

    /// <summary>The keys of the columns the user hid.</summary>
    public IReadOnlyList<string> HiddenColumns { get; init; } = [];

    /// <summary>The keys of the columns the user showed that are hidden by default.</summary>
    public IReadOnlyList<string> ShownColumns { get; init; } = [];

    /// <summary>The keys of the columns the user pinned to the start.</summary>
    public IReadOnlyList<string> ColumnsPinnedToStart { get; init; } = [];

    /// <summary>The keys of the columns the user pinned to the end.</summary>
    public IReadOnlyList<string> ColumnsPinnedToEnd { get; init; } = [];

    /// <summary>The keys of the columns the user unpinned that are pinned by default.</summary>
    public IReadOnlyList<string> UnpinnedColumns { get; init; } = [];

    /// <summary>The widths the user gave, in pixels by column key.</summary>
    public IReadOnlyDictionary<string, int> ColumnWidths { get; init; } = new Dictionary<string, int>();

    /// <summary>Whether the user chose the compact rows of a <c>RowSummary</c> (<see langword="true"/>) or the full table (<see langword="false"/>); <see langword="null"/> for the default.</summary>
    public bool? SummaryView { get; init; }

    /// <summary>The keys of the row groups the user folded or unfolded against their default.</summary>
    public IReadOnlyList<string> ToggledGroups { get; init; } = [];

    /// <summary>Whether nothing differs from what the page declares.</summary>
    [JsonIgnore]
    public bool IsEmpty =>
        ColumnOrder is not { Count: > 0 } && HiddenColumns is not { Count: > 0 } && ShownColumns is not { Count: > 0 }
        && ColumnsPinnedToStart is not { Count: > 0 } && ColumnsPinnedToEnd is not { Count: > 0 } && UnpinnedColumns is not { Count: > 0 }
        && ColumnWidths is not { Count: > 0 } && SummaryView is null && ToggledGroups is not { Count: > 0 };
}
