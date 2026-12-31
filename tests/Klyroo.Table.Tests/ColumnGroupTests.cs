using Bunit;
using Klyroo.Query;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>Column groups (<see cref="KlyDataListColumnGroup{TItem}"/>): a header of several rows with colspan, rowspan and the headers of each body cell.</summary>
public sealed class ColumnGroupTests : TableHarness
{
    private static void Group(RenderTreeBuilder b, ref int seq, string title, Action<RenderTreeBuilder> content, string? cls = null)
    {
        b.OpenComponent<KlyDataListColumnGroup<Person>>(seq);
        b.AddComponentParameter(seq + 1, nameof(KlyDataListColumnGroup<Person>.Title), title);
        if (cls is not null) b.AddComponentParameter(seq + 2, nameof(KlyDataListColumnGroup<Person>.Class), cls);
        b.AddComponentParameter(seq + 3, nameof(KlyDataListColumnGroup<Person>.ChildContent), (Microsoft.AspNetCore.Components.RenderFragment)(cb => content(cb)));
        b.CloseComponent();
        seq += 10;
    }

    // Name | Work (Team | Pay (Salary | Hired))
    private static void Nested(RenderTreeBuilder b)
    {
        var s = 1;
        Column(b, ref s, "name", "Name");
        Group(b, ref s, "Work", w =>
        {
            var t = 100;
            Column(w, ref t, "team", "Team");
            Group(w, ref t, "Pay", p =>
            {
                var u = 200;
                Column(p, ref u, "salary", "Salary", format: "N0");
                Column(p, ref u, "hired", "Hired");
            });
        });
    }

    // Name | Work (Pay (Salary) | Team) | Hired: a column after a group, and a column of a group after a nested group.
    private static void ColumnsAroundGroups(RenderTreeBuilder b)
    {
        var s = 1;
        Column(b, ref s, "name", "Name");
        Group(b, ref s, "Work", w =>
        {
            var t = 100;
            Group(w, ref t, "Pay", p =>
            {
                var u = 200;
                Column(p, ref u, "salary", "Salary", format: "N0");
            });
            Column(w, ref t, "team", "Team");
        });
        Column(b, ref s, "hired", "Hired");
    }

    [Fact]
    public void Columns_keep_the_order_of_the_markup_around_and_inside_groups()
    {
        // The columns of a group register when the group renders, after the columns that follow it in the markup: their place comes from the place of the group.
        Prepare();
        DataListContext<Person>? context = null;
        var cut = Mount(columns: ColumnsAroundGroups, before: b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => context = c));
            b.CloseComponent();
        });

        Assert.Equal(["name", "salary", "team", "hired"], context!.Columns.Select(c => c.ResolvedKey));
        var rows = cut.FindAll("thead tr");
        Assert.Equal(["Name", "Work", "Hired"], rows[0].QuerySelectorAll("th").Select(th => th.TextContent.Trim()));
        Assert.Equal(["Pay", "Team"], rows[1].QuerySelectorAll("th").Select(th => th.TextContent.Trim()));
        string Id(string text) => cut.FindAll("thead th").Single(th => th.TextContent.Trim() == text).Id!;
        var cells = cut.FindAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td");
        Assert.Equal([Id("Name"), $"{Id("Work")} {Id("Pay")} {Id("Salary")}", $"{Id("Work")} {Id("Team")}", Id("Hired")], cells.Select(td => td.GetAttribute("headers")));
    }

    [Fact]
    public void Groups_make_a_header_row_per_level_with_colspan_rowspan_and_colgroup_scope()
    {
        Prepare();
        var cut = Mount(columns: Nested);

        var rows = cut.FindAll("thead tr");
        Assert.Equal(3, rows.Count);
        var top = rows[0].QuerySelectorAll("th");
        Assert.Equal(["Name", "Work"], top.Select(th => th.TextContent.Trim()));
        Assert.Equal("3", top[0].GetAttribute("rowspan"));
        Assert.Equal("col", top[0].GetAttribute("scope"));
        Assert.Equal("colgroup", top[1].GetAttribute("scope"));
        Assert.Equal("3", top[1].GetAttribute("colspan"));
        Assert.Equal("column-group", top[1].GetAttribute("data-slot"));

        var middle = rows[1].QuerySelectorAll("th");
        Assert.Equal(["Team", "Pay"], middle.Select(th => th.TextContent.Trim()));
        Assert.Equal("2", middle[0].GetAttribute("rowspan"));
        Assert.Equal("2", middle[1].GetAttribute("colspan"));

        var leaves = rows[2].QuerySelectorAll("th");
        Assert.Equal(["Salary", "Hired"], leaves.Select(th => th.TextContent.Trim()));
        Assert.All(leaves, th => Assert.Null(th.GetAttribute("rowspan")));
    }

    [Fact]
    public void Each_body_cell_names_its_groups_and_its_column_in_headers()
    {
        Prepare();
        var cut = Mount(columns: Nested);

        string Id(string text) => cut.FindAll("thead th").Single(th => th.TextContent.Trim() == text).Id!;
        var cells = cut.FindAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td");
        Assert.Equal(Id("Name"), cells[0].GetAttribute("headers"));
        Assert.Equal($"{Id("Work")} {Id("Team")}", cells[1].GetAttribute("headers"));
        Assert.Equal($"{Id("Work")} {Id("Pay")} {Id("Salary")}", cells[2].GetAttribute("headers"));
        Assert.Equal($"{Id("Work")} {Id("Pay")} {Id("Hired")}", cells[3].GetAttribute("headers"));
        var ids = cut.FindAll("thead th[id]").Select(th => th.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void A_table_without_groups_keeps_one_header_row_without_ids_or_headers()
    {
        Prepare();
        var cut = Mount();

        Assert.Single(cut.FindAll("thead tr"));
        Assert.Empty(cut.FindAll("thead th[id], thead th[rowspan], thead th[colspan], td[headers]"));
        Assert.Null(cut.Find("thead tr").GetAttribute("data-header-level"));
    }

    [Fact]
    public void The_selection_box_and_the_actions_span_every_header_row()
    {
        Prepare();
        var cut = Mount(columns: Nested,
            list: l => l.Add(x => x.Selectable, true),
            table: t => t.Add(x => x.RowActions, [new DataListRowAction<Person> { Key = "edit", Label = "Edit", OnExecute = _ => Task.CompletedTask }]));

        Assert.Equal("3", cut.Find("thead th[data-key=select]").GetAttribute("rowspan"));
        Assert.Equal("3", cut.Find("thead th[data-key=actions]").GetAttribute("rowspan"));
        Assert.Empty(cut.FindAll("thead tr")[1].QuerySelectorAll("th[data-key=select]"));
    }

    [Fact]
    public async Task A_group_split_by_a_hidden_or_moved_column_is_drawn_over_each_run()
    {
        Prepare();
        DataListContext<Person>? context = null;
        var cut = Mount(columns: Nested, before: b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => context = c));
            b.CloseComponent();
        });

        await cut.InvokeAsync(() => context!.SetColumnVisible("team", false));
        var top = cut.FindAll("thead tr")[0].QuerySelectorAll("th");
        Assert.Equal("2", top.Single(th => th.TextContent.Trim() == "Work").GetAttribute("colspan"));

        await cut.InvokeAsync(() => context!.SetColumnVisible("team", true));
        await cut.InvokeAsync(() => context!.MoveColumn("name", 2));
        var groups = cut.FindAll("thead th[data-slot=column-group]").Select(th => th.TextContent.Trim()).ToList();
        Assert.Equal(2, groups.Count(g => g == "Work"));
    }

    [Fact]
    public void A_virtualized_table_counts_the_header_rows()
    {
        Prepare();
        var cut = Mount(columns: Nested, table: t => t.Add(x => x.Virtualize, true));

        Assert.Equal((4 + 3).ToString(System.Globalization.CultureInfo.InvariantCulture), cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Equal(["1", "2", "3"], cut.FindAll("thead tr").Select(r => r.GetAttribute("aria-rowindex")));
        Assert.Equal("4", cut.FindAll("tbody tr[data-slot=row]")[0].GetAttribute("aria-rowindex"));
    }

    [Fact]
    public void A_group_takes_its_classes_and_the_slot_of_the_theme()
    {
        Prepare();
        var cut = Mount(columns: b =>
        {
            var s = 1;
            Group(b, ref s, "People", g =>
            {
                var t = 100;
                Column(g, ref t, "name", "Name");
                Column(g, ref t, "team", "Team");
            }, cls: "my-group");
        }, table: t => t.Add(x => x.Ui, new DataListUi { Header = new() { GroupCell = "extra-group" } }));

        var th = cut.Find("th[data-slot=column-group]");
        Assert.Contains("my-group", th.ClassList);
        Assert.Contains("extra-group", th.ClassList);
        Assert.Contains("text-center", th.ClassList);
        Assert.Equal("2", th.GetAttribute("colspan"));
    }

    [Fact]
    public async Task The_groups_are_header_rows_of_the_xlsx_export()
    {
        Prepare();
        DataListContext<Person>? context = null;
        Mount(columns: Nested, before: b =>
        {
            b.OpenComponent<CaptureContext>(0);
            b.AddComponentParameter(1, nameof(CaptureContext.OnContext), (Action<DataListContext<Person>>)(c => context = c));
            b.CloseComponent();
        });

        using var stream = new MemoryStream();
        await context!.WriteXlsxAsync(stream, People(), new DataListXlsxOptions { Culture = System.Globalization.CultureInfo.InvariantCulture }, Xunit.TestContext.Current.CancellationToken);
        stream.Position = 0;
        using var zip = new System.IO.Compression.ZipArchive(stream);
        using var reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var sheet = await reader.ReadToEndAsync(Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("<mergeCell ref=\"B1:D1\"/>", sheet, StringComparison.Ordinal);
        Assert.Contains("<mergeCell ref=\"C2:D2\"/>", sheet, StringComparison.Ordinal);
        Assert.Contains("<mergeCell ref=\"A1:A3\"/>", sheet, StringComparison.Ordinal);
        Assert.Contains("<pane ySplit=\"3\"", sheet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_static_render_draws_the_columns_of_the_groups()
    {
        // A static render (SSR) draws the page once, with no OnAfterRender: the columns of a group, which register after the table drew its header and rows, must still be in it.
        Prepare(interactive: false);
        var fragment = (Microsoft.AspNetCore.Components.RenderFragment)(b =>
        {
            b.OpenComponent<KlyDataList<Person>>(0);
            b.AddComponentParameter(1, nameof(KlyDataList<Person>.Schema), PersonSchema);
            b.AddComponentParameter(2, nameof(KlyDataList<Person>.UrlSync), false);
            b.AddComponentParameter(3, nameof(KlyDataList<Person>.Items), People());
            b.AddComponentParameter(4, nameof(KlyDataList<Person>.ChildContent), (Microsoft.AspNetCore.Components.RenderFragment)(lb =>
            {
                lb.OpenComponent<KlyDataListTable<Person>>(0);
                lb.AddComponentParameter(1, nameof(KlyDataListTable<Person>.ChildContent), (Microsoft.AspNetCore.Components.RenderFragment)(cb => ColumnsAroundGroups(cb)));
                lb.CloseComponent();
            }));
            b.CloseComponent();
        });
        await using var renderer = new Microsoft.AspNetCore.Components.Web.HtmlRenderer(Services, Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<StaticHost>(Microsoft.AspNetCore.Components.ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(StaticHost.ChildContent)] = fragment }));
            return output.ToHtmlString();
        });

        var document = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(html);
        var rows = document.QuerySelectorAll("thead tr");
        Assert.Equal(["Name", "Work", "Hired"], rows[0].QuerySelectorAll("th").Select(th => th.TextContent.Trim()));
        Assert.Equal(["Pay", "Team"], rows[1].QuerySelectorAll("th").Select(th => th.TextContent.Trim()));
        Assert.Equal(["Salary"], rows[2].QuerySelectorAll("th").Select(th => th.TextContent.Trim()));
        var first = document.QuerySelectorAll("tbody tr[data-slot=row]")[0].QuerySelectorAll("td");
        Assert.Equal(["Alice Martin", "120,000", "Backend", "3/15/2024"], first.Select(td => td.TextContent.Trim()));
    }
}

/// <summary>Renders its content: the root of a static render.</summary>
public sealed class StaticHost : Microsoft.AspNetCore.Components.ComponentBase
{
    /// <summary>The content.</summary>
    [Microsoft.AspNetCore.Components.Parameter] public Microsoft.AspNetCore.Components.RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
}
