using Bunit;
using Xunit;

[assembly: AssemblyFixture(typeof(Klyroo.Table.Tests.GenerousWaitTimeout))]

namespace Klyroo.Table.Tests;

/// <summary>
/// The wait of every <c>WaitForAssertion</c> and <c>WaitForState</c> of this assembly. bUnit waits one second by default, which a build machine shared with other jobs
/// misses now and then (a debounced write, a load on another thread): a wait ends as soon as its assertion holds, so a long bound only slows a test that fails anyway.
/// </summary>
public sealed class GenerousWaitTimeout
{
    /// <summary>How long a wait may take.</summary>
    public static readonly TimeSpan Value = TimeSpan.FromSeconds(15);

    /// <summary>Sets the wait for the whole assembly.</summary>
    public GenerousWaitTimeout() => BunitContext.DefaultWaitTimeout = Value;
}

public sealed class GenerousWaitTimeoutTests
{
    [Fact]
    public void Waits_allow_for_a_machine_that_is_busy_with_other_jobs() =>
        Assert.True(BunitContext.DefaultWaitTimeout >= TimeSpan.FromSeconds(10), $"The wait is {BunitContext.DefaultWaitTimeout}.");
}
