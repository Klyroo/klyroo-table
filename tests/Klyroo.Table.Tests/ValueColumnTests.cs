using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>A column over a function (<see cref="KlyDataListColumn{TItem, TValue}.Value"/>) instead of an expression, and the setter of its own.</summary>
public sealed class ValueColumnTests : TableHarness
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static Employee[] Staff() =>
    [
        new() { Id = 1, Name = "Alice", Salary = 100m, Code = "A" },
        new() { Id = 2, Name = "Bob", Salary = 90m, Code = "B" },
        new() { Id = 3, Name = "Claire", Salary = 120m, Code = "C" },
    ];

    private static KlyDataListColumn<Employee, T> Column<T>(params (string Name, object? Value)[] values)
    {
        var column = new KlyDataListColumn<Employee, T>();
        foreach (var (name, value) in values) column.GetType().GetProperty(name)!.SetValue(column, value);
        return column;
    }

    private IRenderedComponent<KlyDataList<Employee>> List(Action<ComponentParameterCollectionBuilder<KlyDataListColumn<Employee, decimal>>> column, bool schema = true) =>
        Render<KlyDataList<Employee>>(p => p
            .Add(x => x.Schema, schema ? DataListSchema.For<Employee>(s => s.Field(e => e.Salary)) : null)
            .Add(x => x.Items, Staff())
            .Add(x => x.UrlSync, false)
            .AddChildContent<KlyDataListTable<Employee>>(t => t.AddChildContent(column)));

    [Fact]
    public void A_function_shows_sorts_and_totals_its_value_without_a_schema()
    {
        Prepare();
        var cut = Render<ValueColumnPage>(p => p.Add(x => x.Rows, Staff()));

        Assert.Equal(["Alice", "1,200", "A-1"], cut.FindAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td").Select(c => c.TextContent.Trim()));
        Assert.Contains("3,720", cut.Find("tfoot").TextContent);

        cut.FindAll("thead button").First(b => b.TextContent.Contains("Yearly", StringComparison.Ordinal)).Click();
        Assert.Equal(["Bob", "Alice", "Claire"], cut.FindAll("tbody tr[data-slot=row]").Select(r => r.QuerySelector("td")!.TextContent.Trim()));
        // Without a key the function names no field: its header is plain text.
        Assert.DoesNotContain(cut.FindAll("thead button"), b => b.TextContent.Contains("Reference", StringComparison.Ordinal));
    }

    [Fact]
    public void With_a_schema_the_key_names_the_field_the_header_sorts_by()
    {
        Prepare();
        var schema = DataListSchema.For<Employee>(s => s.RowKey(e => e.Id).Field(e => e.Name).Field(e => e.Salary, f => f.Key("yearly").Sortable()));
        var cut = Render<ValueColumnPage>(p => p.Add(x => x.Rows, Staff()).Add(x => x.Schema, schema));

        cut.FindAll("thead button").First(b => b.TextContent.Contains("Yearly", StringComparison.Ordinal)).Click();
        Assert.Equal("Bob", cut.Find("tbody tr[data-slot=row] td").TextContent.Trim());
    }

    [Fact]
    public async Task SetValue_writes_the_edited_value_of_a_function()
    {
        Prepare();
        var rows = Staff();
        var cut = Render<ValueColumnPage>(p => p.Add(x => x.Rows, rows).Add(x => x.Mode, DataListEditMode.Cell));
        AngleSharp.Dom.IElement Cell() => cut.FindAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td")[1];

        await Cell().TriggerEventAsync("onklycelledit", new KlyCellEditEventArgs { Action = "start" });
        await cut.Find("[data-kly-editor] [data-kly-edit-field]").ChangeAsync(new ChangeEventArgs { Value = "2400" });
        await Cell().TriggerEventAsync("onklycelledit", new KlyCellEditEventArgs { Action = "commit" });

        Assert.Equal(200m, rows[0].Salary);
        Assert.Equal("2,400", Cell().TextContent.Trim());
    }

    [Fact]
    public void SetValue_replaces_the_setter_of_the_property_and_a_function_alone_writes_nothing()
    {
        var row = Staff()[0];
        var both = Column<string>(("Property", (Expression<Func<Employee, string>>)(e => e.Name)), ("SetValue", (Action<Employee, string>)((e, name) => e.Name = name.Trim())));
        Assert.True(both.TryWriteEditValue(row, "  Alicia "));
        Assert.Equal("Alicia", row.Name);
        // init only: the property has no setter of its own, SetValue has the last word.
        Assert.False(Column<string>(("Property", (Expression<Func<Employee, string>>)(e => e.Code))).TryWriteEditValue(row, "Z"));
        Assert.False(Column<string>(("Value", (Func<Employee, string>)(e => e.Name))).TryWriteEditValue(row, "Z"));
        // The setter of a property of the row, without SetValue.
        Assert.True(Column<string>(("Property", (Expression<Func<Employee, string>>)(e => e.Name))).TryWriteEditValue(row, "Ann"));
        Assert.Equal("Ann", row.Name);
        Assert.False(Column<decimal>(("Value", (Func<Employee, decimal>)(e => e.Salary)), ("SetValue", (Action<Employee, decimal>)((e, v) => e.Salary = v))).TryWriteEditValue(row, null));
    }

    [Fact]
    public void A_function_that_meets_a_null_is_an_empty_cell_and_follows_its_parameter()
    {
        var column = new KlyDataListColumn<ColumnNullPathTests.Ticket, string>();
        void Set(Func<ColumnNullPathTests.Ticket, string> value) => column.GetType().GetProperty("Value")!.SetValue(column, value);
        Set(t => t.Owner!.Name);
        Assert.Null(column.ReadText(new(1, "T", null), null, Inv));
        Assert.Equal("Ann", column.ReadText(new(1, "T", new("Ann")), null, Inv));
        Assert.True(column.CanExport(null));
        Assert.Equal("Ann", column.ValueReader(null)(new(1, "T", new("Ann")), Inv).Text);
        Set(t => t.Title);
        Assert.Equal("T", column.ReadText(new(1, "T", null), null, Inv));
    }

    [Fact]
    public void A_column_takes_exactly_one_of_a_property_and_a_function()
    {
        Prepare();
        var none = Assert.Throws<InvalidOperationException>(() => List(c => c.Add(x => x.Title, "Pay")));
        Assert.Contains("needs a Property or a Value", none.Message);
        var both = Assert.Throws<InvalidOperationException>(() => List(c => c.Add(x => x.Property, e => e.Salary).Add(x => x.Value, e => e.Salary)));
        Assert.Contains("not both", both.Message);
        var unnamed = Assert.Throws<InvalidOperationException>(() => List(c => c.Add(x => x.Value, e => e.Salary).Add(x => x.Sortable, true)));
        Assert.Contains("has no Key", unnamed.Message);
        // Nothing describes a schema: a function without a key names no field.
        var schemaless = Assert.Throws<InvalidOperationException>(() => List(c => c.Add(x => x.Value, e => e.Salary), schema: false));
        Assert.Contains("a Value and a Key", schemaless.Message);
    }
}
