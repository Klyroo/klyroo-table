using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Columns declared inside a component of their own, which register after the table drew its rows.</summary>
public sealed class NestedColumnTests : TableHarness
{
    // Two components deep: the column registers after the table drew its rows.
    private static void Wrap(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b, int seq, RenderFragment content)
    {
        b.OpenComponent<CascadingValue<string>>(seq);
        b.AddComponentParameter(seq + 1, nameof(CascadingValue<string>.Value), "wrapper");
        b.AddComponentParameter(seq + 2, nameof(CascadingValue<string>.IsFixed), true);
        b.AddComponentParameter(seq + 3, nameof(CascadingValue<string>.ChildContent), content);
        b.CloseComponent();
    }

    [Fact]
    public void A_column_inside_wrapper_components_shows_in_every_row()
    {
        Prepare();
        var cut = Mount(columns: b =>
        {
            var s = 1;
            Column(b, ref s, "name", "Name");
            Wrap(b, 50, w => Wrap(w, 60, inner =>
            {
                var t = 100;
                Column(inner, ref t, "team", "Team");
            }));
        });

        Assert.Equal(["Name", "Team"], cut.FindAll("thead th").Select(th => th.TextContent.Trim()));
        var first = cut.FindAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td");
        Assert.Equal(["Alice Martin", "Backend"], first.Select(td => td.TextContent.Trim()));
    }
}
