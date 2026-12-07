using Microsoft.Playwright;
using NUnit.Framework;

namespace Regression.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class LoginTests : UiTestBase
{
    [Test, Category("UI"), Category("Smoke")]
    public async Task MemberCanSignInThroughTheBrowser()
    {
        await Page.GotoAsync("/login");
        await Page.GetByLabel("Username").FillAsync("member");
        await Page.GetByLabel("Password").FillAsync("demo-password");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Task board" })).ToBeVisibleAsync();
    }
}
