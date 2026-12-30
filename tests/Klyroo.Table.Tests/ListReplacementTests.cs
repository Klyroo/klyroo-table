using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A list with a new <c>@key</c> takes over the query keys, the preferences and the persisted result of the list it replaces. Two lists that stay on the page and share one are a mistake that throws.</summary>
public sealed class ListReplacementTests : TableHarness
{
    private static readonly JsonTypeInfo<DataListResult<Person>> ResultJson =
        (JsonTypeInfo<DataListResult<Person>>)new JsonSerializerOptions(JsonSerializerDefaults.Web) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() }.GetTypeInfo(typeof(DataListResult<Person>));

    public enum Shared { Url, Preferences, PersistedResult }

    /// <summary>One list per name, each with its name as <c>@key</c>, and all of them sharing one key.</summary>
    private sealed class Host : ComponentBase
    {
        [Parameter] public string[] Names { get; set; } = [];

        [Parameter] public Shared Shared { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            foreach (var name in Names)
            {
                builder.OpenComponent<KlyDataList<Person>>(0);
                builder.SetKey(name);
                builder.AddComponentParameter(1, nameof(KlyDataList<Person>.Schema), PersonSchema);
                builder.AddComponentParameter(2, nameof(KlyDataList<Person>.Items), People());
                builder.AddComponentParameter(3, nameof(KlyDataList<Person>.UrlSync), Shared == Shared.Url);
                if (Shared == Shared.Preferences) builder.AddComponentParameter(4, nameof(KlyDataList<Person>.PreferencesKey), "people");
                if (Shared == Shared.PersistedResult) builder.AddComponentParameter(5, nameof(KlyDataList<Person>.ResultJson), ResultJson);
                builder.AddComponentParameter(6, nameof(KlyDataList<Person>.ChildContent), (RenderFragment)(list =>
                {
                    list.OpenComponent<KlyDataListTable<Person>>(0);
                    list.AddComponentParameter(1, nameof(KlyDataListTable<Person>.ChildContent), (RenderFragment)(columns =>
                    {
                        var seq = 0;
                        Column(columns, ref seq, "name", "Name");
                    }));
                    list.CloseComponent();
                }));
                builder.CloseComponent();
            }
        }
    }

    private IRenderedComponent<Host> RenderHost(Shared shared, params string[] names) =>
        Render<Host>(p => p.Add(x => x.Names, names).Add(x => x.Shared, shared));

    // Runs after everything the renderer had queued, the checks of the lists included.
    private async Task SettleAsync()
    {
        for (var i = 0; i < 4; i++) await Renderer.Dispatcher.InvokeAsync(async () => await Task.Yield());
    }

    // bUnit throws an error from Render when it is already there, and hands it to the renderer otherwise.
    private async Task<Exception> ErrorOfAsync(Action render) =>
        Record.Exception(render) ?? await Renderer.UnhandledException.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);

    private static string MessageOf(Shared shared) => shared switch
    {
        Shared.Url => "is already claimed by",
        Shared.Preferences => "use the PreferencesKey 'people'",
        _ => "persist their prerendered result under the key",
    };

    [Theory]
    [InlineData(Shared.Url)]
    [InlineData(Shared.Preferences)]
    [InlineData(Shared.PersistedResult)]
    public async Task A_list_with_a_new_key_takes_over_from_the_one_it_replaces(Shared shared)
    {
        Prepare();
        var cut = RenderHost(shared, "a");
        foreach (var next in new[] { "b", "c", "d" })
        {
            cut.Render(p => p.Add(x => x.Names, [next]));
            await SettleAsync();
            Assert.False(Renderer.UnhandledException.IsCompleted);
            cut.WaitForAssertion(() => Assert.Equal(4, cut.FindAll("tbody tr").Count));
        }

        // The last one owns the key: it was not given back by the lists disposed after it took it.
        var error = await ErrorOfAsync(() => cut.Render(p => p.Add(x => x.Names, ["d", "e"])));
        Assert.Contains(MessageOf(shared), Assert.IsType<InvalidOperationException>(error).Message);
    }

    [Theory]
    [InlineData(Shared.Url)]
    [InlineData(Shared.Preferences)]
    [InlineData(Shared.PersistedResult)]
    public async Task Two_lists_of_one_page_that_share_a_key_throw(Shared shared)
    {
        Prepare();
        var error = await ErrorOfAsync(() => RenderHost(shared, "a", "b"));
        Assert.Contains(MessageOf(shared), Assert.IsType<InvalidOperationException>(error).Message);
    }

    [Theory]
    [InlineData(Shared.Url)]
    [InlineData(Shared.Preferences)]
    [InlineData(Shared.PersistedResult)]
    public void A_static_page_with_two_lists_that_share_a_key_throws_while_it_renders(Shared shared)
    {
        Prepare(interactive: false);
        var error = Assert.Throws<InvalidOperationException>(() => RenderHost(shared, "a", "b"));
        Assert.Contains(MessageOf(shared), error.Message);
    }

    [Fact]
    public async Task The_new_list_follows_the_address()
    {
        Prepare();
        var navigation = Services.GetRequiredService<NavigationManager>();
        var cut = RenderHost(Shared.Url, "a");
        cut.Render(p => p.Add(x => x.Names, ["b"]));
        await SettleAsync();

        navigation.NavigateTo("/?f.name=Alice");

        cut.WaitForAssertion(() => Assert.Contains("Alice Martin", Assert.Single(cut.FindAll("tbody tr")).TextContent));
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }
}
