using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Klyroo.Table;

/// <summary>
/// The store of a list without another one: the grouped cookie <see cref="DataListColumnPreferences.CookieName"/>, or a localStorage entry in a Hybrid web view, through the script of the package.
/// A static render and a prerender read the cookie from the request instead (<see cref="ServerColumnPreferences"/>).
/// </summary>
internal sealed class BrowserPreferencesStore(IJSRuntime js, Func<ILogger?> logger) : IDataListPreferencesStore
{
    private bool _overflowLogged;

    public async ValueTask<DataListPreferences?> LoadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            return DataListColumnPreferences.Decode(await js.InvokeAsync<string?>("Klyroo.tools.readColumnPrefs", cancellationToken, key)).ToPreferences();
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // No browser side (a test, a circuit that ended).
            return null;
        }
    }

    public async ValueTask SaveAsync(string key, DataListPreferences preferences, CancellationToken cancellationToken)
    {
        if (DataListColumnPreferences.From(preferences).Encode() is not { } encoded)
        {
            // Too many overrides for a cookie: they stay in memory and the cookie keeps its last value.
            if (!_overflowLogged)
            {
                _overflowLogged = true;
                logger()?.LogWarning("The column preferences '{Key}' are longer than {Max} characters, too long for a cookie: they apply until the page is reloaded.", key, DataListColumnPreferences.MaxEncodedLength);
            }
            return;
        }
        try
        {
            await js.InvokeVoidAsync("Klyroo.tools.writeColumnPrefs", cancellationToken, key, encoded);
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            // No browser side.
        }
    }
}

/// <summary>
/// Saves the preferences of one list to the store of the app: after a pause in the changes, one save at a time, always the latest. It runs on the thread of the renderer, so it needs no lock.
/// </summary>
/// <param name="store">The store of the app.</param>
/// <param name="key">The key of the list.</param>
/// <param name="prepare">Called before each save with what it is about to save; gives what to save, or <see langword="null"/> to save nothing.</param>
/// <param name="logger">Where a failure is written.</param>
internal sealed class DataListPreferencesWriter(IDataListPreferencesStore store, string key, Func<DataListPreferences, Task<DataListPreferences?>> prepare, Func<ILogger?> logger)
{
    /// <summary>How long the user has to stop changing things before they are saved: a column dragged over five others is one save.</summary>
    internal static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

    private DataListPreferences? _pending;
    private CancellationTokenSource? _waiting;
    private CancellationTokenSource? _saving;
    private bool _running;
    private bool _flushing;

    public void Save(DataListPreferences preferences)
    {
        _pending = preferences;
        _waiting?.Cancel();
        // The save that runs is old already. The next one starts once it ended, so a slow answer cannot put the old preferences back.
        _saving?.Cancel();
        if (!_running) _ = RunAsync();
    }

    /// <summary>Saves what waits without the pause: the list goes away.</summary>
    public void Flush()
    {
        _flushing = true;
        _waiting?.Cancel();
    }

    private async Task RunAsync()
    {
        _running = true;
        while (_pending is { } next)
        {
            if (!_flushing && !await PauseAsync()) continue;
            next = _pending;
            _pending = null;
            using var saving = _saving = new CancellationTokenSource();
            try
            {
                if (await prepare(next) is { } prepared && !saving.IsCancellationRequested) await store.SaveAsync(key, prepared, saving.Token);
            }
            catch (OperationCanceledException) when (saving.IsCancellationRequested)
            {
                // Newer preferences replaced these: the loop saves them next.
            }
            catch (Exception exception)
            {
                logger()?.LogError(exception, "The preferences '{Key}' of a data list could not be saved. They apply until the page is reloaded, and the next change saves them again.", key);
            }
            _saving = null;
        }
        _running = false;
    }

    // False when another change came meanwhile (the pause starts again), or the list goes away (nothing waits any more).
    private async Task<bool> PauseAsync()
    {
        using var waiting = _waiting = new CancellationTokenSource();
        try
        {
            await Task.Delay(Delay, waiting.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            _waiting = null;
        }
    }
}
