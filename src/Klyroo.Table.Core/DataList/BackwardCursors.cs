namespace Klyroo.Table;

/// <summary>
/// The cursor of a state that pages backward (<see cref="DataListController{TItem}.PreviousPageState"/>). <see cref="Klyroo.Query.DataListState"/> holds one cursor, which pages forward:
/// a backward one is the cursor of the source behind a mark no source writes (a control character), so the state still compares, persists and reads back as one value.
/// The address writes it under its own key (<c>cb</c>), never with the mark.
/// </summary>
internal static class BackwardCursors
{
    private const char Mark = '\u0002';

    public static string Wrap(string before) => Mark + before;

    public static bool IsBackward(string? cursor) => cursor is { Length: > 1 } && cursor[0] == Mark;

    public static bool TryUnwrap(string? cursor, out string before)
    {
        if (IsBackward(cursor))
        {
            before = cursor![1..];
            return true;
        }
        before = "";
        return false;
    }
}
