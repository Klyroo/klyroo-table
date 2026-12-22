using Bunit;
using Klyroo.UI;
using Xunit;

namespace Klyroo.Table.Tests;

public enum Level { Junior, Senior, PrincipalEngineer }

/// <summary>A mutable row: its members have setters, except <see cref="Code"/> (init only).</summary>
public sealed class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Salary { get; set; }
    public bool Active { get; set; }
    public Level Level { get; set; }
    public DateOnly Hired { get; set; }
    public string Code { get; init; } = "";
}

/// <summary>Inline editing of the table (<see cref="KlyDataListTable{TItem}.EditMode"/>): the markup, the editors, the checks and the commits. The keys are tested in tests/js/cell-editing.test.mjs.</summary>
public sealed class EditingTests : TableHarness
{
    private static Employee[] Staff() =>
    [
        new() { Id = 1, Name = "Alice", Salary = 100m, Active = true, Level = Level.Senior, Hired = new(2024, 3, 15), Code = "A1" },
        new() { Id = 2, Name = "Bob", Salary = 90m, Active = false, Level = Level.Junior, Hired = new(2025, 1, 10), Code = "B2" },
    ];

    private IRenderedComponent<EditingPage> Page(Employee[] rows, Action<ComponentParameterCollectionBuilder<EditingPage>>? configure = null, bool interactive = true)
    {
        Prepare(interactive);
        return Render<EditingPage>(p =>
        {
            p.Add(x => x.Rows, rows);
            configure?.Invoke(p);
        });
    }

    private static AngleSharp.Dom.IElement Cell(IRenderedComponent<EditingPage> cut, int row, int column) =>
        cut.FindAll("tbody tr[data-slot=row]")[row].QuerySelectorAll("td")[column];

    private static Task Send(IRenderedComponent<EditingPage> cut, int row, int column, string action) =>
        Cell(cut, row, column).TriggerEventAsync("onklycelledit", new KlyCellEditEventArgs { Action = action });

    private static AngleSharp.Dom.IElement Field(IRenderedComponent<EditingPage> cut) => cut.Find("[data-kly-editor] [data-kly-edit-field]");

    [Fact]
    public void Without_an_edit_mode_the_cells_are_plain()
    {
        var cut = Page(Staff(), p => p.Add(x => x.Mode, DataListEditMode.None));

        Assert.Empty(cut.FindAll("[data-kly-editable], [aria-readonly]"));
        Assert.Null(cut.Find("table").GetAttribute("data-kly-edit"));
        Assert.Null(cut.Find("table").GetAttribute("role"));
    }

    [Fact]
    public void The_edit_mode_makes_a_grid_and_marks_the_editable_and_read_only_cells()
    {
        var cut = Page(Staff());

        var table = cut.Find("table");
        Assert.Equal("grid", table.GetAttribute("role"));
        Assert.Equal("cell", table.GetAttribute("data-kly-edit"));
        Assert.Equal("true", Cell(cut, 0, 0).GetAttribute("data-kly-editable"));
        Assert.Equal("true", Cell(cut, 0, 6).GetAttribute("aria-readonly"));
        // CanEdit refuses the level of the second row.
        Assert.Equal("true", Cell(cut, 0, 3).GetAttribute("data-kly-editable"));
        Assert.Equal("true", Cell(cut, 1, 3).GetAttribute("aria-readonly"));
        Assert.Single(JSInterop.Invocations["Klyroo.tools.gridNavigation"]);
    }

    [Fact]
    public void A_static_render_edits_nothing()
    {
        var cut = Page(Staff(), interactive: false);

        Assert.Empty(cut.FindAll("[data-kly-editable], [aria-readonly]"));
    }

    [Fact]
    public async Task A_committed_cell_is_reported_then_written_to_the_row()
    {
        var rows = Staff();
        var commits = new List<DataListCellCommitArgs<Employee>>();
        var cut = Page(rows, p => p.Add(x => x.OnCellCommit, (DataListCellCommitArgs<Employee> e) => commits.Add(e)));

        await Send(cut, 0, 0, "start");
        var field = Field(cut);
        Assert.Equal("Name", field.GetAttribute("aria-label"));
        Assert.False(string.IsNullOrEmpty(field.Id));
        Assert.Equal("Alice", field.GetAttribute("value"));
        await field.ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Alicia" });
        await Send(cut, 0, 0, "commit");

        var commit = Assert.Single(commits);
        Assert.Equal(("name", "Alice", "Alicia"), (commit.ColumnKey, commit.OldValue, commit.NewValue));
        Assert.Same(rows[0], commit.Item);
        Assert.Equal("Alicia", rows[0].Name);
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
        Assert.Equal("Alicia", Cell(cut, 0, 0).TextContent.Trim());
    }

    [Fact]
    public async Task A_cancelled_cell_keeps_its_value_and_reports_nothing()
    {
        var rows = Staff();
        var commits = 0;
        var cut = Page(rows, p => p.Add(x => x.OnCellCommit, (DataListCellCommitArgs<Employee> _) => commits++));

        await Send(cut, 0, 0, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Zed" });
        await Send(cut, 0, 0, "cancel");

        Assert.Equal(0, commits);
        Assert.Equal("Alice", rows[0].Name);
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
    }

    [Fact]
    public async Task A_value_the_column_refuses_keeps_the_editor_with_a_message_tied_to_the_field()
    {
        var rows = Staff();
        var commits = 0;
        var cut = Page(rows, p => p
            .Add(x => x.NameCheck, (Employee _, string? name) => string.IsNullOrWhiteSpace(name) ? "A name is required" : null)
            .Add(x => x.OnCellCommit, (DataListCellCommitArgs<Employee> _) => commits++));

        await Send(cut, 0, 0, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "" });
        await Send(cut, 0, 0, "commit");

        var error = cut.Find("[data-slot=cell-edit-error]");
        Assert.Equal("A name is required", error.TextContent);
        Assert.Equal("alert", error.GetAttribute("role"));
        var field = Field(cut);
        Assert.Equal("true", field.GetAttribute("aria-invalid"));
        Assert.Equal(error.Id, field.GetAttribute("aria-describedby"));
        Assert.Equal(0, commits);
        Assert.Equal("Alice", rows[0].Name);
    }

    [Fact]
    public async Task An_asynchronous_check_can_refuse_a_value()
    {
        var rows = Staff();
        var cut = Page(rows, p => p.Add(x => x.NameCheckAsync, async (Employee e, string? name, CancellationToken _) =>
        {
            await Task.Yield();
            return name == "Bob" && e.Id != 2 ? "Bob is taken" : null;
        }));

        await Send(cut, 0, 0, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Bob" });
        await Send(cut, 0, 0, "commit");

        cut.WaitForAssertion(() => Assert.Equal("Bob is taken", cut.Find("[data-slot=cell-edit-error]").TextContent));
        Assert.Equal("Alice", rows[0].Name);
    }

    [Fact]
    public async Task The_handler_can_refuse_or_cancel_a_commit()
    {
        var rows = Staff();
        var refuse = true;
        var cut = Page(rows, p => p.Add(x => x.OnCellCommit, (DataListCellCommitArgs<Employee> e) =>
        {
            if (refuse) e.Error = "The server said no";
            else e.Cancel = true;
        }));

        await Send(cut, 0, 0, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Alicia" });
        await Send(cut, 0, 0, "commit");
        Assert.Equal("The server said no", cut.Find("[data-slot=cell-edit-error]").TextContent);

        refuse = false;
        await Send(cut, 0, 0, "commit");
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
        Assert.Equal("Alice", rows[0].Name);
    }

    [Fact]
    public async Task A_number_field_reads_the_text_and_refuses_what_is_not_a_number()
    {
        var rows = Staff();
        var cut = Page(rows);

        await Send(cut, 0, 1, "start");
        Assert.Equal("decimal", Field(cut).GetAttribute("inputmode"));
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "lots" });
        await Send(cut, 0, 1, "commit");
        Assert.Equal("Enter a valid value", cut.Find("[data-slot=cell-edit-error]").TextContent);
        Assert.Equal("lots", Field(cut).GetAttribute("value"));

        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "125" });
        await Send(cut, 0, 1, "commit");
        Assert.Equal(125m, rows[0].Salary);
    }

    [Fact]
    public async Task Booleans_enums_and_dates_get_their_own_editors()
    {
        var rows = Staff();
        var cut = Page(rows);

        await Send(cut, 0, 2, "start");
        Assert.Equal("checkbox", Field(cut).GetAttribute("type"));
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = false });
        await Send(cut, 0, 2, "commit");
        Assert.False(rows[0].Active);

        await Send(cut, 0, 3, "start");
        Assert.Contains("Senior", cut.Find("[data-kly-editor]").TextContent, StringComparison.Ordinal);
        await Send(cut, 0, 3, "cancel");

        await Send(cut, 0, 4, "start");
        Assert.Equal("date", Field(cut).GetAttribute("type"));
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "2026-01-02" });
        await Send(cut, 0, 4, "commit");
        Assert.Equal(new DateOnly(2026, 1, 2), rows[0].Hired);
    }

    [Fact]
    public async Task An_init_only_member_is_reported_but_not_written()
    {
        var rows = Staff();
        DataListCellCommitArgs<Employee>? commit = null;
        var cut = Page(rows, p => p.Add(x => x.OnCellCommit, (DataListCellCommitArgs<Employee> e) => commit = e));

        await Send(cut, 0, 5, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Z9" });
        await Send(cut, 0, 5, "commit");

        Assert.Equal("Z9", commit!.NewValue);
        Assert.Equal("A1", rows[0].Code);
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
    }

    [Fact]
    public async Task Starting_another_cell_commits_the_open_one()
    {
        var rows = Staff();
        var cut = Page(rows);

        await Send(cut, 0, 0, "start");
        await Field(cut).ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Alicia" });
        await Send(cut, 1, 0, "start");

        Assert.Equal("Alicia", rows[0].Name);
        Assert.Single(cut.FindAll("[data-kly-editor]"));
        Assert.Equal("Bob", Field(cut).GetAttribute("value"));
    }

    [Fact]
    public async Task The_row_mode_opens_every_editable_cell_and_commits_them_together()
    {
        var rows = Staff();
        var commits = new List<DataListRowCommitArgs<Employee>>();
        var cut = Page(rows, p => p.Add(x => x.Mode, DataListEditMode.Row).Add(x => x.OnRowCommit, (DataListRowCommitArgs<Employee> e) => commits.Add(e)));

        Assert.Equal("row", cut.Find("table").GetAttribute("data-kly-edit"));
        await Send(cut, 0, 1, "start");
        Assert.Equal(6, cut.FindAll("[data-kly-editor]").Count);
        Assert.Single(cut.FindAll("[data-slot=row-edit-actions]"));

        var fields = cut.FindAll("[data-kly-editor] [data-kly-edit-field]");
        await fields[0].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Alicia" });
        await cut.FindAll("[data-kly-editor] [data-kly-edit-field]")[1].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "150" });
        await cut.Find("[data-slot=row-edit-save]").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        var commit = Assert.Single(commits);
        Assert.Equal(["name", "salary"], commit.ChangedKeys.Order());
        Assert.Equal(("Alicia", 150m), (rows[0].Name, rows[0].Salary));
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
    }

    [Fact]
    public async Task A_row_refused_by_the_handler_stays_open_and_cancel_drops_it()
    {
        var rows = Staff();
        var cut = Page(rows, p => p.Add(x => x.Mode, DataListEditMode.Row).Add(x => x.OnRowCommit, (DataListRowCommitArgs<Employee> e) => e.Error = "Conflict"));

        await Send(cut, 0, 0, "start");
        await cut.FindAll("[data-kly-editor] [data-kly-edit-field]")[0].ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "Alicia" });
        await Send(cut, 0, 0, "commit");
        Assert.Equal("Conflict", cut.Find("[data-slot=row-edit-error]").TextContent);

        await cut.Find("[data-slot=row-edit-cancel]").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.Empty(cut.FindAll("[data-kly-editor]"));
        Assert.Equal("Alice", rows[0].Name);
    }
}
