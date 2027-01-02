using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The names of the filter operators in every message table the library ships.</summary>
public sealed class OperatorLabelTests
{
    [Fact]
    public void Every_operator_has_a_label_in_every_locale()
    {
        foreach (var (code, messages) in KlyTableLocales.Tables)
        {
            foreach (var op in Enum.GetValues<FilterOperator>())
            {
                var label = messages.OperatorLabel(op);
                Assert.False(string.IsNullOrWhiteSpace(label), $"{code}: {op}");
                Assert.NotEqual(op.ToString(), label);
            }
        }
    }

    [Fact]
    public void The_text_operators_that_are_opt_in_read_as_words()
    {
        Assert.Equal("starts with", KlyTableLocales.En.OperatorLabel(FilterOperator.StartsWith));
        Assert.Equal("ends with", KlyTableLocales.En.OperatorLabel(FilterOperator.EndsWith, forTag: true));
        Assert.Equal("commence par", KlyTableLocales.Fr.OperatorLabel(FilterOperator.StartsWith));
        Assert.Equal("se termine par", KlyTableLocales.Fr.OperatorLabel(FilterOperator.EndsWith));
    }
}
