using System.Reflection;
using Bunit;
using Klyroo.UI.Theming;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The C# surface of the slots: every slot of the theme has one property of <see cref="DataListUi"/>, and no property is without a slot.</summary>
public sealed class DataListUiTests : TableHarness
{
    // Every string property, with an instance of DataListUi that sets that one only.
    private static IEnumerable<(string Path, DataListUi Ui)> Properties()
    {
        foreach (var property in typeof(DataListUi).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.PropertyType == typeof(string))
            {
                var ui = new DataListUi();
                property.SetValue(ui, "mark");
                yield return (property.Name, ui);
                continue;
            }
            foreach (var inner in property.PropertyType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.Equal(typeof(string), inner.PropertyType);
                var area = Activator.CreateInstance(property.PropertyType)!;
                inner.SetValue(area, "mark");
                var ui = new DataListUi();
                property.SetValue(ui, area);
                yield return ($"{property.Name}.{inner.Name}", ui);
            }
        }
    }

    [Fact]
    public void Every_slot_of_the_theme_is_reached_through_exactly_one_property()
    {
        var slots = ToolsThemes.DataList().Slots.Keys.ToList();
        var reached = slots.ToDictionary(slot => slot, _ => new List<string>(), StringComparer.Ordinal);

        foreach (var (path, ui) in Properties())
        {
            var own = slots.Where(slot => ((IKlySlotOverrides)ui).For(slot) == "mark").ToList();
            Assert.True(own.Count == 1, $"{path} sets {own.Count} slots: {string.Join(", ", own)}");
            reached[own[0]].Add(path);
        }

        Assert.All(reached, pair => Assert.True(pair.Value.Count == 1, $"The slot '{pair.Key}' has {pair.Value.Count} properties: {string.Join(", ", pair.Value)}"));
    }

    [Fact]
    public void The_classes_of_an_area_reach_its_parts()
    {
        Prepare();

        var cut = Mount(
            table: t => t.Add(x => x.Ui, new DataListUi { Table = new() { Cell = "my-cell" }, Header = new() { Cell = "my-header" } }),
            list: p => p.Add(x => x.Ui, new DataListUi { Root = "my-root" }));

        Assert.Contains("my-root", cut.Find("[data-slot=root]").ClassName, StringComparison.Ordinal);
        Assert.All(cut.FindAll("tbody td"), cell => Assert.Contains("my-cell", cell.ClassName!, StringComparison.Ordinal));
        Assert.All(cut.FindAll("thead th"), cell => Assert.Contains("my-header", cell.ClassName!, StringComparison.Ordinal));
    }

    [Fact]
    public void Two_sets_with_the_same_classes_are_equal()
    {
        // An inline set is new at each render: the resolved classes are kept only when it equals the one before.
        Assert.Equal(new DataListUi { Tree = new() { Cell = "a" } }, new DataListUi { Tree = new() { Cell = "a" } });
        Assert.NotEqual(new DataListUi { Tree = new() { Cell = "a" } }, new DataListUi { Tree = new() { Cell = "b" } });
    }
}
