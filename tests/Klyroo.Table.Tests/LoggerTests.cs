using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Table.Tests;

/// <summary>The list asks the logger factory for its logger once, not at every load, count or remote option that passes it on.</summary>
public sealed class LoggerTests : TableHarness
{
    private sealed class CountingFactory : ILoggerFactory
    {
        // The loggers of the list; the components it renders may ask for theirs too.
        public int Created { get; private set; }

        public ILogger CreateLogger(string categoryName)
        {
            if (categoryName == "Klyroo.Table.DataList") Created++;
            return new Logger(categoryName);
        }

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }

        // A new instance at each call, as a factory that wraps its providers may build.
        private sealed class Logger(string category) : ILogger
        {
            public string Category { get; } = category;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => false;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
            }
        }
    }

    [Fact]
    public void The_logger_of_a_list_is_made_once()
    {
        var factory = new CountingFactory();
        Services.AddSingleton<ILoggerFactory>(factory);
        Prepare();
        var cut = Mount();

        var first = cut.Instance.Logger;
        for (var i = 0; i < 5; i++) Assert.Same(first, cut.Instance.Logger);
        Assert.NotNull(first);
        Assert.Equal(1, factory.Created);
    }
}
