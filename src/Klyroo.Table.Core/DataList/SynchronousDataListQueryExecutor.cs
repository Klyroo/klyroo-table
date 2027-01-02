using Klyroo.Query;

namespace Klyroo.Table;

/// <summary>
/// The executor of a <c>Queryable</c> list when the app registers no other: <c>Count()</c> and <c>ToList()</c>, on the thread that asks. <b>It blocks that thread while the database answers</b>: in Blazor Server
/// that is the thread of the circuit, in WebAssembly the only thread of the page. Use it for tests, small local databases and providers with no asynchronous API;
/// register an asynchronous <see cref="IAsyncQueryExecutor"/> for a real database (for EF Core, <c>EfAsyncQueryExecutor.Instance</c> of <c>Klyroo.Query.EntityFrameworkCore</c>).
/// The cancellation token is checked before each query, not during it.
/// </summary>
public sealed class SynchronousDataListQueryExecutor : IAsyncQueryExecutor
{
    /// <summary>Creates an executor. Use <see cref="Instance"/> rather than your own.</summary>
    public SynchronousDataListQueryExecutor() { }

    /// <summary>The shared instance.</summary>
    public static SynchronousDataListQueryExecutor Instance { get; } = new();

    /// <summary>Counts the rows of a query with <c>Count()</c>, on the calling thread. The token is checked once, before the query runs.</summary>
    public ValueTask<int> CountAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(query.Count());
    }

    /// <summary>Loads the rows of a query with <c>ToList()</c>, on the calling thread. The token is checked once, before the query runs.</summary>
    public ValueTask<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(query.ToList());
    }
}

/// <summary>The provider of a <c>Queryable</c> source: the request becomes queries (<see cref="QueryableDataList"/>), an <see cref="IAsyncQueryExecutor"/> runs them, and the result is assembled.</summary>
internal static class DataListQueryableProvider
{
    public static DataListProvider<T> Create<T>(DataListSchema<T> schema, IQueryable<T> source, IAsyncQueryExecutor executor) =>
        async (request, cancellationToken) =>
        {
            // The queries run one after the other: they usually share one DbContext, which does not allow two at once.
            var query = schema.Apply(source, request);
            var rows = await executor.ToListAsync(query.Rows, cancellationToken).ConfigureAwait(false);
            int? total = query.WantsTotal ? await executor.CountAsync(query.Matching, cancellationToken).ConfigureAwait(false) : null;
            List<DataListFacetResult>? facets = null;
            foreach (var facet in schema.FacetQueries(source, request))
            {
                var buckets = await executor.ToListAsync(facet.Buckets, cancellationToken).ConfigureAwait(false);
                int? missing = facet.Missing is null ? null : await executor.CountAsync(facet.Missing, cancellationToken).ConfigureAwait(false);
                (facets ??= []).Add(facet.ToResult(buckets, missing));
            }
            return schema.ToResult(request, rows, total, facets);
        };
}
