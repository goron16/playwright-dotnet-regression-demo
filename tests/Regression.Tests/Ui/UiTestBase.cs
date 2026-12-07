using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace Regression.Tests;

public abstract class UiTestBase : PageTest
{
    protected virtual bool ReuseSignIn => false;
    private bool tracing;

    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = TestEnvironment.BaseUrl,
        StorageState = ReuseSignIn ? TestEnvironment.AuthState : null
    };

    [SetUp]
    public async Task StartTraceAsync()
    {
        await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true, Sources = true });
        tracing = true;
    }

    [TearDown]
    public async Task SaveTraceAsync()
    {
        if (!tracing) return;
        tracing = false;
        Directory.CreateDirectory(TestEnvironment.TraceDirectory);
        var name = TestContext.CurrentContext.Test.Name;
        var path = Path.Combine(TestEnvironment.TraceDirectory, $"{name}-{Guid.NewGuid():N}.zip");
        await Context.Tracing.StopAsync(new() { Path = path });
        TestContext.AddTestAttachment(path, "Playwright trace");
    }
}
