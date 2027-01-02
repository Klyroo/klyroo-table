using System.Globalization;
using System.Runtime.CompilerServices;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Groups ordered by the text of their value format that value once per group, not once per comparison of the sort.</summary>
public sealed class GroupSortTests
{
    // A value with no order of its own: the groups sort by its text. The box counts how many times that text is made.
    private sealed record Code(int Value, StrongBox<int> Formats)
    {
        public override string ToString()
        {
            Formats.Value++;
            return $"Code {Value:D3}";
        }
    }

    private sealed record Row(int Id, Code Code);

    [Fact]
    public void The_text_of_each_group_is_made_once_for_its_key_and_once_for_its_label_and_the_order()
    {
        var formats = new StrongBox<int>();
        var codes = Enumerable.Range(0, 200).Select(i => new Code(i, formats)).ToArray();
        // Every group twice, in an order the sort has work to do on.
        var rows = Enumerable.Range(0, 400).Select(i => new Row(i, codes[(i * 7919) % 200])).ToList();

        var groups = DataListGroupBy<Row>.By(r => r.Code).BuildGroups(rows, null, new KlyTableMessages(), CultureInfo.InvariantCulture);

        Assert.Equal(200, groups.Count);
        Assert.Equal(Enumerable.Range(0, 200).Select(i => $"Code {i:D3}"), groups.Select(g => g.Label));
        Assert.All(groups, g => Assert.Equal(2, g.Items.Count));
        // One for the key of the group, one for its label, which the sort reuses.
        Assert.Equal(400, formats.Value);
    }

    [Fact]
    public void An_explicit_order_still_comes_first_and_the_rest_sorts_by_text()
    {
        var formats = new StrongBox<int>();
        var codes = Enumerable.Range(0, 5).Select(i => new Code(i, formats)).ToArray();
        var rows = Enumerable.Reverse(codes).Select((c, i) => new Row(i, c)).ToList();

        var groups = DataListGroupBy<Row>.By(r => r.Code, order: [codes[3], codes[1]]).BuildGroups(rows, null, new KlyTableMessages(), CultureInfo.InvariantCulture);

        Assert.Equal(["Code 003", "Code 001", "Code 000", "Code 002", "Code 004"], groups.Select(g => g.Label));
    }
}
