using System.Text.Json;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace Regression.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
[Category("API")]
public sealed class TaskApiTests : PlaywrightTest
{
    [TestCase("")]
    [TestCase("invalid-demo-token")]
    public async Task MissingOrInvalidCredentialsReturn401(string token)
    {
        await WithClientAsync(token, async client =>
        {
            var response = await client.GetAsync("/api/admin/summary");
            Assert.That(response.Status, Is.EqualTo(401));
            Assert.That(response.Headers["www-authenticate"], Does.StartWith("Bearer"));
        });
    }

    [TestCase("demo-member-token", 403)]
    [TestCase("demo-admin-token", 200)]
    public async Task AdminEndpointEnforcesRole(string token, int expectedStatus)
    {
        await WithClientAsync(token, async client =>
        {
            var response = await client.GetAsync("/api/admin/summary");
            Assert.That(response.Status, Is.EqualTo(expectedStatus));
            if (expectedStatus == 200)
            {
                using var body = JsonDocument.Parse(await response.TextAsync());
                Assert.That(body.RootElement.GetProperty("taskCount").GetInt32(), Is.GreaterThanOrEqualTo(0));
            }
        });
    }

    [Test, Category("Smoke")]
    public async Task CreateReturns201AndTaskCanBeReadBack()
    {
        await WithClientAsync("demo-member-token", async client =>
        {
            var title = $"API regression {Guid.NewGuid():N}";
            var created = await client.PostAsync("/api/tasks", new() { DataObject = new { title } });
            Assert.That(created.Status, Is.EqualTo(201));

            using var body = JsonDocument.Parse(await created.TextAsync());
            var id = body.RootElement.GetProperty("id").GetGuid();
            var path = $"/api/tasks/{id}";
            Assert.Multiple(() =>
            {
                Assert.That(id, Is.Not.EqualTo(Guid.Empty));
                Assert.That(created.Headers["location"], Is.EqualTo(path));
                Assert.That(body.RootElement.GetProperty("title").GetString(), Is.EqualTo(title));
                Assert.That(body.RootElement.GetProperty("status").GetString(), Is.EqualTo("open"));
            });

            var fetched = await client.GetAsync(path);
            Assert.That(fetched.Status, Is.EqualTo(200));
            using var saved = JsonDocument.Parse(await fetched.TextAsync());
            Assert.Multiple(() =>
            {
                Assert.That(saved.RootElement.GetProperty("id").GetGuid(), Is.EqualTo(id));
                Assert.That(saved.RootElement.GetProperty("title").GetString(), Is.EqualTo(title));
                Assert.That(saved.RootElement.GetProperty("status").GetString(), Is.EqualTo("open"));
            });
        });
    }

    [Test]
    public async Task BlankTitleReturnsValidationError()
    {
        await WithClientAsync("demo-member-token", async client =>
        {
            var response = await client.PostAsync("/api/tasks", new() { DataObject = new { title = " " } });
            Assert.That(response.Status, Is.EqualTo(400));
            using var body = JsonDocument.Parse(await response.TextAsync());
            Assert.That(body.RootElement.GetProperty("error").GetString(), Does.Contain("1 to 100"));
        });
    }

    [Test]
    public async Task UnknownTaskReturns404()
    {
        await WithClientAsync("demo-member-token", async client =>
        {
            var response = await client.GetAsync($"/api/tasks/{Guid.NewGuid()}");
            Assert.That(response.Status, Is.EqualTo(404));
        });
    }

    private async Task WithClientAsync(string token, Func<IAPIRequestContext, Task> exercise)
    {
        var headers = new Dictionary<string, string>();
        if (token.Length > 0) headers.Add("Authorization", $"Bearer {token}");

        var client = await Playwright.APIRequest.NewContextAsync(new()
        {
            BaseURL = TestEnvironment.BaseUrl,
            ExtraHTTPHeaders = headers
        });
        try
        {
            await exercise(client);
        }
        finally
        {
            await client.DisposeAsync();
        }
    }
}
