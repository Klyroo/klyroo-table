using System.Text.Json;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Column preferences in a store of the app: read before the rows, saved after a pause with the latest wins, and never in the way of the list when the store fails.</summary>
public sealed class PreferencesStoreTests : TableHarness
{
    // A save renders nothing, and bUnit checks a wait only after a render.
    private static async Task Eventually(Action assertion)
    {
        for (var tries = 0; ; tries++)
        {
            try
            {
                assertion();
                return;
            }
            catch (Xunit.Sdk.XunitException) when (tries < 200)
            {
                await Task.Delay(25, Xunit.TestContext.Current.CancellationToken);
            }
        }
    }

    private sealed class Store : IDataListPreferencesStore
    {
        public DataListPreferences? Saved { get; set; }
        public Func<Task>? OnLoad { get; set; }
        public Func<CancellationToken, Task>? OnSave { get; set; }
        public List<string> Loads { get; } = [];
        public List<DataListPreferences> Saves { get; } = [];

        public async ValueTask<DataListPreferences?> LoadAsync(string key, CancellationToken cancellationToken)
        {
            Loads.Add(key);
            if (OnLoad is not null) await OnLoad();
            return Saved;
        }

        public async ValueTask SaveAsync(string key, DataListPreferences preferences, CancellationToken cancellationToken)
        {
            Saves.Add(preferences);
            if (OnSave is not null) await OnSave(cancellationToken);
            Saved = preferences;
        }
    }

    private readonly Store _store = new();
    private readonly List<string> _logs = [];
    private DataListContext<Person> _context = null!;

    private IRenderedComponent<KlyDataList<Person>> MountWithStore(bool interactive = true, bool parameter = false, string? key = "people list", string? prerendered = null)
    {
        Services.AddSingleton<ILoggerFactory>(new ListLoggerFactory(_logs));
        if (!parameter) Services.AddSingleton<IDataListPreferencesStore>(_store);
        if (prerendered is null) Prepare(interactive);
        else
        {
            // The persisted state builds the services, so nothing can be registered after it: not even by Prepare.
            Services.AddKlyrooTable();
            JSInterop.Mode = JSRuntimeMode.Loose;
            AddBunitPersistentComponentState().Persist("kly-dl-cols:people_list", prerendered);
            SetRendererInfo(new RendererInfo("Server", true));
        }
        return Mount(
            list: p =>
            {
                p.Add(x => x.PreferencesKey, key);
                if (parameter) p.Add(x => x.PreferencesStore, _store);
            },
            before: b =>
            {
                b.OpenComponent<CaptureContext>(0);
                b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
                b.CloseComponent();
            });
    }

    private static string[] Headers(IRenderedComponent<KlyDataList<Person>> cut) => [.. cut.FindAll("thead th").Select(h => h.TextContent.Trim())];

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void The_list_shows_the_columns_of_the_store(bool interactive, bool parameter)
    {
        _store.Saved = new DataListPreferences { HiddenColumns = ["team", "gone"], ColumnOrder = ["salary", "name", "team"] };

        var cut = MountWithStore(interactive, parameter);

        Assert.Equal(["Salary", "Name"], Headers(cut));
        // The key keeps only what a cookie takes, whatever the store.
        Assert.Equal(["people_list"], _store.Loads);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.EndsWith("ColumnPrefs", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_preferences_of_the_prerender_spare_the_store_a_second_call()
    {
        var cut = MountWithStore(prerendered: "v1!hteam");

        Assert.Equal(["Name", "Salary"], Headers(cut));
        Assert.Empty(_store.Loads);
        await cut.InvokeAsync(() => _context.SetColumnVisible("salary", false));
        await Eventually(() => Assert.Equal(["salary", "team"], Assert.Single(_store.Saves).HiddenColumns));
        Assert.Empty(_store.Loads);
    }

    [Fact]
    public async Task Changes_are_saved_once_after_a_pause_with_the_latest_state()
    {
        var cut = MountWithStore();

        await cut.InvokeAsync(() =>
        {
            _context.SetColumnVisible("team", false);
            _context.SetColumnPinned("name", DataListPin.Start);
            _context.SetColumnWidth("name", 300);
        });
        Assert.Empty(_store.Saves);

        await Eventually(() => Assert.Single(_store.Saves));
        var saved = _store.Saves[0];
        Assert.Equal(["team"], saved.HiddenColumns);
        Assert.Equal(["name"], saved.ColumnsPinnedToStart);
        Assert.Equal(300, saved.ColumnWidths["name"]);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "Klyroo.tools.writeColumnPrefs");

        await cut.InvokeAsync(_context.ResetColumns);
        await Eventually(() => Assert.Equal(2, _store.Saves.Count));
        Assert.True(_store.Saves[1].IsEmpty);
    }

    [Fact]
    public async Task A_slow_save_is_cancelled_and_never_runs_beside_the_next_one()
    {
        var first = new TaskCompletionSource();
        CancellationToken firstToken = default;
        _store.OnSave = token =>
        {
            if (_store.Saves.Count > 1) return Task.CompletedTask;
            firstToken = token;
            return first.Task;
        };
        var cut = MountWithStore();
        await cut.InvokeAsync(() => _context.SetColumnVisible("team", false));
        await Eventually(() => Assert.Single(_store.Saves));

        await cut.InvokeAsync(() => _context.SetColumnVisible("salary", false));
        Assert.True(firstToken.IsCancellationRequested);
        await Task.Delay(DataListPreferencesWriter.Delay * 1.5, Xunit.TestContext.Current.CancellationToken);
        // The first one ignores its token: the second waits for it, so that it is written last.
        Assert.Single(_store.Saves);
        first.SetResult();

        await Eventually(() => Assert.Equal(2, _store.Saves.Count));
        await Eventually(() => Assert.Equal(["salary", "team"], _store.Saved!.HiddenColumns));
    }

    [Fact]
    public async Task Leaving_the_page_saves_at_once_what_was_waiting()
    {
        var cut = MountWithStore();
        await cut.InvokeAsync(() => _context.SetColumnVisible("team", false));

        await DisposeComponentsAsync();

        Assert.Equal(["team"], Assert.Single(_store.Saves).HiddenColumns);
    }

    [Fact]
    public async Task A_store_that_fails_is_logged_and_the_list_goes_on()
    {
        _store.OnLoad = () => throw new InvalidOperationException("database down");
        _store.OnSave = _ => throw new InvalidOperationException("database down");

        var cut = MountWithStore();

        Assert.Equal(["Name", "Team", "Salary"], Headers(cut));
        Assert.Equal(4, cut.FindAll("tbody tr").Count);
        Assert.Contains(_logs, l => l.Contains("could not be loaded", StringComparison.Ordinal));

        // What the store has is unknown: a save would erase it, so the list asks again first, and saves nothing when that fails.
        await cut.InvokeAsync(() => _context.SetColumnVisible("team", false));
        Assert.Equal(["Name", "Salary"], Headers(cut));
        await Eventually(() => Assert.Equal(2, _store.Loads.Count));
        Assert.Empty(_store.Saves);

        // Back again: the stored preferences and the change of the user are put together.
        _store.OnLoad = null;
        _store.Saved = new DataListPreferences { ColumnWidths = new Dictionary<string, int> { ["name"] = 222 } };
        await cut.InvokeAsync(() => _context.SetColumnPinned("name", DataListPin.Start));
        await Eventually(() => Assert.Contains(_logs, l => l.Contains("could not be saved", StringComparison.Ordinal)));
        var attempt = Assert.Single(_store.Saves);
        Assert.Equal(["team"], attempt.HiddenColumns);
        Assert.Equal(["name"], attempt.ColumnsPinnedToStart);
        Assert.Equal(222, attempt.ColumnWidths["name"]);
    }

    [Fact]
    public async Task What_the_user_changes_while_the_store_answers_is_kept()
    {
        var answer = new TaskCompletionSource();
        _store.Saved = new DataListPreferences { HiddenColumns = ["salary"], ColumnsPinnedToEnd = ["name"] };
        _store.OnLoad = () => answer.Task;
        var cut = MountWithStore();
        await cut.InvokeAsync(() => _context.SetColumnPinned("name", DataListPin.Start));

        answer.SetResult();

        await Eventually(() => Assert.Equal(["Name", "Team"], Headers(cut)));
        Assert.Equal(DataListPin.Start, _context.ColumnStates.Single(c => c.Key == "name").Pinned);
    }

    [Fact]
    public void A_store_without_a_key_throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() => MountWithStore(parameter: true, key: null));

        Assert.Contains(nameof(KlyDataList<Person>.PreferencesKey), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_store_the_browser_keeps_them_at_once()
    {
        Prepare();
        JSInterop.Setup<string?>("Klyroo.tools.readColumnPrefs", "people").SetResult("v1!hteam");
        var cut = Mount(list: p => p.Add(x => x.PreferencesKey, "people"), before: b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => _context = c));
            b.CloseComponent();
        });
        Assert.Equal(["Name", "Salary"], Headers(cut));

        await cut.InvokeAsync(() => _context.SetColumnVisible("salary", false));

        Assert.Equal(new object?[] { "people", "v1!hsalary~team" }, JSInterop.Invocations["Klyroo.tools.writeColumnPrefs"].Single().Arguments);
    }

    [Fact]
    public void Preferences_make_a_round_trip_through_json()
    {
        var preferences = new DataListPreferences
        {
            ColumnOrder = ["b", "a"],
            HiddenColumns = ["c"],
            ShownColumns = ["d"],
            ColumnsPinnedToStart = ["a"],
            ColumnsPinnedToEnd = ["b"],
            UnpinnedColumns = ["e"],
            ColumnWidths = new Dictionary<string, int> { ["a"] = 120 },
            SummaryView = false,
            ToggledGroups = ["Backend"],
        };

        var json = JsonSerializer.Serialize(preferences);
        var read = JsonSerializer.Deserialize<DataListPreferences>(json)!;

        Assert.DoesNotContain("IsEmpty", json, StringComparison.Ordinal);
        Assert.Equal(json, JsonSerializer.Serialize(read));
        Assert.False(read.IsEmpty);
        // The internal form keeps everything too, and a hand-written JSON may leave anything out.
        Assert.Equal(json, JsonSerializer.Serialize(DataListColumnPreferences.From(read).ToPreferences()));
        var partial = JsonSerializer.Deserialize<DataListPreferences>("""{"HiddenColumns":null,"ColumnWidths":null}""")!;
        Assert.True(partial.IsEmpty);
        Assert.True(DataListColumnPreferences.From(partial).IsEmpty);
    }
}
