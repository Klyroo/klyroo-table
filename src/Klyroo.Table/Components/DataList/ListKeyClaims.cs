using System.Runtime.CompilerServices;

namespace Klyroo.Table;

/// <summary>
/// The keys that only one list of a scope can use at a time. Blazor creates the list that replaces another one (a new <c>@key</c>) before it disposes the old one, so in an
/// interactive render a key that is taken is only a conflict when its owner is still there once the render is over: <see cref="ListKeyClaim.ThrowIfConflicted"/> tells.
/// </summary>
internal sealed class ListKeyClaims
{
    private readonly ConditionalWeakTable<IServiceProvider, List<ListKeyClaim>> _alive = [];

    /// <summary>Takes <paramref name="key"/>. A static render never comes back to a list, so there a key that is taken throws at once.</summary>
    public ListKeyClaim Claim(IServiceProvider services, string key, string conflict, bool interactive)
    {
        var alive = _alive.GetOrCreateValue(services);
        lock (alive)
        {
            var owners = alive.Where(c => c.Key == key).ToArray();
            if (owners.Length > 0 && !interactive) throw new InvalidOperationException(conflict);
            var claim = new ListKeyClaim(alive, key, conflict, owners);
            alive.Add(claim);
            return claim;
        }
    }
}

/// <summary>A key a list holds. Dispose it with the list.</summary>
internal sealed class ListKeyClaim(List<ListKeyClaim> alive, string key, string conflict, ListKeyClaim[] owners) : IDisposable
{
    // The lists that held the key when this one took it. Emptied once judged, so a list replaced many times does not keep the ones before it in memory.
    private ListKeyClaim[] _owners = owners;

    public string Key { get; } = key;

    /// <summary>Call it once the render that created the list is over: throws when the key belongs to another list that is still there.</summary>
    public void ThrowIfConflicted()
    {
        lock (alive)
        {
            if (_owners.Any(alive.Contains)) throw new InvalidOperationException(conflict);
            _owners = [];
        }
    }

    public void Dispose()
    {
        lock (alive)
        {
            alive.Remove(this);
            _owners = [];
        }
    }
}
