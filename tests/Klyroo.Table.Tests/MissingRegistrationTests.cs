using Bunit;
using Klyroo.Query;
using Klyroo.Table;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Table.Tests;

public class MissingRegistrationTests
{
    private sealed record Row(int Id);

    [Fact]
    public async Task A_list_without_AddKlyrooTable_names_the_call()
    {
        await using var context = new BunitContext();
        context.Services.AddKlyrooUi();
        context.SetRendererInfo(new RendererInfo("Static", false));
        var schema = DataListSchema.For<Row>(s => s.RowKey(r => r.Id));
        var error = Assert.Throws<InvalidOperationException>(() => context.Render<KlyDataList<Row>>(p => p.Add(l => l.Schema, schema).Add(l => l.Items, [new Row(1)])));
        Assert.Contains("AddKlyrooTable()", error.Message);
    }
}
