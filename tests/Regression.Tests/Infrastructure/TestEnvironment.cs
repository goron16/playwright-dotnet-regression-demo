using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Regression.Tests;

[SetUpFixture]
public sealed class TestEnvironment
{
    private WebApplication? app;

    public static string BaseUrl { get; private set; } = null!;
    public static string AuthState { get; private set; } = null!;
    public static readonly string TraceDirectory = Path.Combine(
        Environment.GetEnvironmentVariable("QA_ARTIFACTS_DIR") ??
        Path.Combine(TestContext.CurrentContext.WorkDirectory, "artifacts"), "traces");

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        // Port 0 lets the OS pick an unused local port for each test run.
        app = DemoSite.Create(["--urls", "http://127.0.0.1:0"]);
        await app.StartAsync();
        BaseUrl = app.Urls.Single();

        try
        {
            using var playwright = await Playwright.CreateAsync();
            var request = await playwright.APIRequest.NewContextAsync(new() { BaseURL = BaseUrl });
            try
            {
                var response = await request.PostAsync("/login", new()
                {
                    Form = request.CreateFormData().Set("username", "member").Set("password", "demo-password")
                });
                Assert.That(response.Status, Is.EqualTo(200), "Demo login must reach the task board.");
                AuthState = await request.StorageStateAsync();
            }
            finally
            {
                await request.DisposeAsync();
            }
        }
        catch
        {
            await StopAsync();
            throw;
        }
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (app is null) return;
        await app.DisposeAsync();
        app = null;
    }
}
