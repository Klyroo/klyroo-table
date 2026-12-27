using System.Globalization;
using System.Linq.Expressions;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A column whose path meets a null (<c>t =&gt; t.Owner!.Name</c> on a row without an owner) reads as an empty cell, without an exception per row.</summary>
public sealed class ColumnNullPathTests
{
    public sealed record Ticket(int Id, string Title, Owner? Owner);

    public sealed record Owner(string Name);

    [Fact]
    public void A_null_along_the_path_of_a_column_is_an_empty_cell_without_an_exception()
    {
        var thrown = 0;
        var thread = Environment.CurrentManagedThreadId;
        void Count(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
        {
            if (e.Exception is NullReferenceException && Environment.CurrentManagedThreadId == thread) thrown++;
        }

        var column = new KlyDataListColumn<Ticket, string>();
        SetParameter(column, nameof(KlyDataListColumn<Ticket, string>.Property), (Expression<Func<Ticket, string>>)(t => t.Owner!.Name));
        SetParameter(column, nameof(KlyDataListColumnBase<Ticket>.Summary), DataListSummaryKind.Count);
        Ticket[] tickets = [.. Enumerable.Range(1, 200).Select(i => new Ticket(i, $"T{i}", i % 2 == 0 ? new Owner($"Owner {i}") : null))];

        AppDomain.CurrentDomain.FirstChanceException += Count;
        try
        {
            Assert.Null(column.ReadText(tickets[0], null, CultureInfo.InvariantCulture));
            Assert.Equal("Owner 2", column.ReadText(tickets[1], null, CultureInfo.InvariantCulture));
            Assert.Equal(100m, column.ComputeSummary(tickets, null, CultureInfo.InvariantCulture).Number);
            Assert.Null(column.ReadCell(tickets[2], null, CultureInfo.InvariantCulture).Text);
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Count;
        }
        Assert.Equal(0, thrown);
    }

    [Fact]
    public void A_null_row_or_a_path_that_is_not_a_chain_of_members_still_reads_as_an_empty_cell()
    {
        var column = new KlyDataListColumn<Ticket, int>();
        SetParameter(column, nameof(KlyDataListColumn<Ticket, int>.Property), (Expression<Func<Ticket, int>>)(t => t.Owner!.Name.Length));
        Assert.Null(column.ReadText(null!, null, CultureInfo.InvariantCulture));
        Assert.Null(column.ReadText(new Ticket(1, "T", null), null, CultureInfo.InvariantCulture));
        Assert.Equal("3", column.ReadText(new Ticket(1, "T", new Owner("Ann")), null, CultureInfo.InvariantCulture));

        // A method call along the way is read as written, and its null is still caught.
        var call = new KlyDataListColumn<Ticket, string>();
        SetParameter(call, nameof(KlyDataListColumn<Ticket, string>.Property), (Expression<Func<Ticket, string>>)(t => t.Owner!.Name.ToUpperInvariant()));
        Assert.Null(call.ReadText(new Ticket(1, "T", null), null, CultureInfo.InvariantCulture));
        Assert.Equal("ANN", call.ReadText(new Ticket(1, "T", new Owner("Ann")), null, CultureInfo.InvariantCulture));
    }

    private static void SetParameter(object component, string name, object? value) =>
        component.GetType().GetProperty(name)!.SetValue(component, value);
}
