using Klyroo.Query;

namespace Klyroo.Table;

/// <summary>
/// The rows of a data list as one object: what a request may ask for, how a page is loaded, and the news that the rows changed. An app registers it in its container, a page gives it to the
/// list (<c>KlyDataList.Source</c>, in Blazor and in MAUI), and a test replaces it. <see cref="DataListSource{TItem}"/> makes one from a delegate, from rows in memory or from a query.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public interface IDataListSource<TItem>
{
    /// <summary>What a request may ask for. It is the same object for the life of the source: a list takes it once, when it starts.</summary>
    DataListSchema<TItem> Schema { get; }

    /// <summary>Loads a page of rows.</summary>
    /// <param name="request">The page, the sort, the filters and the search, already limited to what <see cref="Schema"/> allows.</param>
    /// <param name="cancellationToken">Cancelled when a newer request replaces this one.</param>
    ValueTask<DataListResult<TItem>> LoadAsync(DataListRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Raised, on any thread, when the rows changed: the lists that show them load their page again and keep their state, their selection and the rows on screen meanwhile. Several changes during a load make one more load.
    /// A source that cannot tell leaves it out: the default one never raises it.
    /// </summary>
    event Action? Changed
    {
        add { }
        remove { }
    }
}

/// <summary>
/// An <see cref="IDataListSource{TItem}"/> made from a <see cref="DataListProvider{T}"/>. Use <see cref="DataListSource.FromItems"/> for rows in memory and <see cref="DataListSource.FromQueryable{TItem}(DataListSchema{TItem}, Func{IQueryable{TItem}}, IAsyncQueryExecutor)"/> for a query.
/// </summary>
/// <typeparam name="TItem">The row type.</typeparam>
public class DataListSource<TItem> : IDataListSource<TItem>
{
    private readonly DataListProvider<TItem> _provider;

    /// <summary>Creates a source.</summary>
    /// <param name="schema">What a request may ask for.</param>
    /// <param name="provider">Loads a page of rows.</param>
    public DataListSource(DataListSchema<TItem> schema, DataListProvider<TItem> provider)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(provider);
        Schema = schema;
        _provider = provider;
    }

    /// <inheritdoc />
    public DataListSchema<TItem> Schema { get; }

    /// <inheritdoc />
    public event Action? Changed;

    /// <inheritdoc />
    public virtual ValueTask<DataListResult<TItem>> LoadAsync(DataListRequest request, CancellationToken cancellationToken) => _provider(request, cancellationToken);

    /// <summary>Tells the lists that the rows changed, from any thread: after a write, or when a server sends news.</summary>
    public void NotifyChanged() => Changed?.Invoke();
}

/// <summary>Makes an <see cref="IDataListSource{TItem}"/> from rows in memory or from a query.</summary>
public static class DataListSource
{
    // The one check of both list components: a source answers with its own schema, so the list must show that one.
    internal static void CheckSchema<TItem>(IDataListSource<TItem>? source, DataListSchema<TItem>? schema, string list, string change)
    {
        if (source is null || schema is null || ReferenceEquals(source.Schema, schema)) return;
        throw new InvalidOperationException(
            $"The Source of this {list} has another schema than the list. Leave Schema out, since the list takes the one of its Source. When the Source changes, give the new one the same schema instance (a static field){change}.");
    }

    /// <summary>A source over rows in memory. After you change a <see cref="List{T}"/> you gave, call <see cref="DataListSource{TItem}.NotifyChanged"/>.</summary>
    /// <param name="schema">What a request may ask for.</param>
    /// <param name="items">The rows. A list is read again on each load; any other sequence is read once, now.</param>
    public static DataListSource<TItem> FromItems<TItem>(DataListSchema<TItem> schema, IEnumerable<TItem> items) => new(schema, schema.InMemoryProvider(items));

    /// <summary>
    /// A source over a query of a database provider. The query is created for each load, so it can come from a context of its own: <c>() => context.Orders.AsNoTracking()</c>.
    /// </summary>
    /// <param name="schema">What a request may ask for.</param>
    /// <param name="query">Gives the query, with the filters that are not the user's already applied.</param>
    /// <param name="executor">Runs the queries: <c>EfAsyncQueryExecutor.Instance</c> for EF Core. <see cref="SynchronousDataListQueryExecutor"/> blocks the thread while the database answers.</param>
    /// <remarks>Nothing here disposes a context that <paramref name="query"/> creates: for a context per load, use the overload that takes a context.</remarks>
    public static DataListSource<TItem> FromQueryable<TItem>(DataListSchema<TItem> schema, Func<IQueryable<TItem>> query, IAsyncQueryExecutor executor)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(executor);
        return new(schema, (request, cancellationToken) => DataListQueryableProvider.Create(schema, query(), executor)(request, cancellationToken));
    }

    /// <summary>
    /// A source over a query of a context that lives for one load: it is created before the load and disposed after it, also when the load fails or is cancelled. With EF Core, <paramref name="createContext"/> is
    /// <c>factory.CreateDbContext</c>, so two lists of a page never share a context.
    /// </summary>
    /// <param name="schema">What a request may ask for.</param>
    /// <param name="createContext">Creates the context of one load.</param>
    /// <param name="query">Gives the query of a context, with the filters that are not the user's already applied.</param>
    /// <param name="executor">Runs the queries: <c>EfAsyncQueryExecutor.Instance</c> for EF Core.</param>
    /// <typeparam name="TItem">The row type.</typeparam>
    /// <typeparam name="TContext">The context, such as a <c>DbContext</c>.</typeparam>
    public static DataListSource<TItem> FromQueryable<TItem, TContext>(DataListSchema<TItem> schema, Func<TContext> createContext, Func<TContext, IQueryable<TItem>> query, IAsyncQueryExecutor executor)
        where TContext : IAsyncDisposable
    {
        ArgumentNullException.ThrowIfNull(createContext);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(executor);
        return new(schema, async (request, cancellationToken) =>
        {
            var context = createContext();
            await using (context.ConfigureAwait(false))
            {
                return await DataListQueryableProvider.Create(schema, query(context), executor)(request, cancellationToken).ConfigureAwait(false);
            }
        });
    }
}

/// <summary>Follows the changes of a source: one refresh at a time, and one more when changes arrived meanwhile, so a source that changes all the time never stops the list from loading.</summary>
internal sealed class DataListSourceWatch<TItem> : IDisposable
{
    private readonly IDataListSource<TItem> _source;
    private readonly Func<Task> _refresh;
    private readonly Lock _gate = new();
    private bool _running;
    private bool _again;
    private volatile bool _disposed;

    public DataListSourceWatch(IDataListSource<TItem> source, Func<Task> refresh)
    {
        _source = source;
        _refresh = refresh;
        source.Changed += OnChanged;
    }

    public IDataListSource<TItem> Source => _source;

    public void Dispose()
    {
        _disposed = true;
        _source.Changed -= OnChanged;
    }

    private void OnChanged()
    {
        lock (_gate)
        {
            if (_disposed) return;
            if (_running)
            {
                _again = true;
                return;
            }
            _running = true;
        }
        _ = RunAsync();
    }

    private async Task RunAsync()
    {
        while (true)
        {
            try
            {
                if (!_disposed) await _refresh().ConfigureAwait(false);
            }
            catch (ObjectDisposedException)
            {
                // The page was left while the refresh waited for its turn. The errors of a load itself are in DataListController.Error.
            }
            catch
            {
                lock (_gate) _running = false;
                throw;
            }
            lock (_gate)
            {
                if (!_again || _disposed)
                {
                    _running = false;
                    return;
                }
                _again = false;
            }
        }
    }
}
