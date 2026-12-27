using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The cards of the grid layout are built again for a new result, not for every render of the grid (a ticked box, a loading flag).</summary>
public sealed class GridCardRenderTests : TableHarness
{
    [Fact]
    public async Task Ticking_a_card_does_not_build_the_other_cards_again_and_a_new_result_does()
    {
        Prepare();
        var built = 0;
        DataListContext<Person>? context = null;
        RenderFragment<Person> template = person => b =>
        {
            built++;
            b.AddContent(0, person.Name);
        };
        var cut = Render<KlyDataList<Person>>(p => p
            .Add(x => x.Schema, PersonSchema)
            .Add(x => x.Items, Enumerable.Range(1, 30).Select(i => new Person(i, $"Person {i:D2}", i % 2 == 0 ? "Backend" : "Frontend", 1000m + i, new DateOnly(2024, 1, 1))).ToArray())
            .Add(x => x.UrlSync, false)
            .Add(x => x.Selectable, true)
            .AddChildContent(b =>
            {
                b.OpenComponent<CaptureContext>(0);
                b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => context = c));
                b.CloseComponent();
                b.OpenComponent<KlyDataListGrid<Person>>(2);
                b.AddComponentParameter(3, nameof(KlyDataListGrid<Person>.ItemTemplate), template);
                b.CloseComponent();
            }));
        cut.WaitForAssertion(() => Assert.Equal(10, cut.FindAll("[data-slot=grid-card]").Count));
        var first = built;
        Assert.True(first >= 10);

        cut.Find("[data-slot=grid-card] input[data-select=row]").Change(true);
        cut.FindAll("[data-slot=grid-card] input[data-select=row]")[3].Change(true);

        Assert.Equal(2, context!.SelectedCount);
        Assert.Equal(2, cut.FindAll("[data-slot=grid-card] input[data-select=row]:checked").Count);
        Assert.Equal(first, built);

        // A new page is a new result: its cards are built.
        await cut.InvokeAsync(() => context.SetState(s => s with { Page = 2 }));
        cut.WaitForAssertion(() => Assert.Contains("Person 20", cut.Find("[data-slot=grid]").TextContent));
        Assert.True(built >= first + 10);
    }
}
