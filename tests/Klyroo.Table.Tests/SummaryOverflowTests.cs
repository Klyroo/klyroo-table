using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Klyroo.Query;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A sum past the largest decimal (about 7.9e28) does not throw during the render of the footer: the total is left empty, and an average that fits is still given.</summary>
public sealed class SummaryOverflowTests : TableHarness
{
    private static readonly decimal Huge = 6e28m;

    private static bool Read(decimal row, out decimal value)
    {
        value = row;
        return true;
    }

    [Fact]
    public void A_sum_that_no_decimal_holds_is_empty_and_the_average_is_still_computed()
    {
        decimal[] rows = [Huge, Huge, 1m];

        var sum = DataListSummaryCalculator.Compute<decimal, decimal>(DataListSummaryKind.Sum, rows, Read, null, CultureInfo.InvariantCulture);
        var average = DataListSummaryCalculator.Compute<decimal, decimal>(DataListSummaryKind.Average, rows, Read, null, CultureInfo.InvariantCulture);

        Assert.True(sum.IsEmpty);
        Assert.NotNull(average.Number);
        Assert.Equal(4e28, (double)average.Number!.Value, 1e24);
    }

    [Fact]
    public void A_sum_that_fits_is_exact()
    {
        // Up to the largest decimal and back: no step overflows, so no precision is lost to double.
        decimal[] rows = [decimal.MaxValue - 1m, 1m, -decimal.MaxValue, 0.5m];
        var sum = DataListSummaryCalculator.Compute<decimal, decimal>(DataListSummaryKind.Sum, rows, Read, null, CultureInfo.InvariantCulture);
        Assert.Equal(0.5m, sum.Number);
    }

    [Fact]
    public void The_footer_of_a_table_whose_total_overflows_renders_with_an_empty_cell()
    {
        Prepare();
        Person[] people = [.. People().Select(p => p with { Salary = Huge })];
        var cut = Mount(items: people, columns: cb =>
        {
            var c = 100;
            Column(cb, ref c, "name", "Name");
            cb.OpenComponent<KlyDataListColumn<Person, decimal>>(c);
            cb.AddComponentParameter(c + 1, nameof(KlyDataListColumn<Person, decimal>.Property), (Expression<Func<Person, decimal>>)(p => p.Salary));
            cb.AddComponentParameter(c + 2, nameof(KlyDataListColumnBase<Person>.Summary), DataListSummaryKind.Sum);
            cb.CloseComponent();
        });

        Assert.Equal(4, cut.FindAll("tbody tr[data-slot=row]").Count);
        var cells = cut.FindAll("tfoot tr td");
        Assert.DoesNotContain(cells, cell => cell.TextContent.Any(char.IsDigit));
    }
}
