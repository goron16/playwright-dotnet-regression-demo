using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Regression.Tests;

internal sealed class TaskBoard(IPage page)
{
    public async Task OpenAsync() => await page.GotoAsync("/tasks");

    public async Task AddAsync(string title)
    {
        await page.GetByLabel("Task title").FillAsync(title);
        await page.GetByRole(AriaRole.Button, new() { Name = "Add task", Exact = true }).ClickAsync();
    }

    public Task ExpectSavedMessageAsync() =>
        Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Task saved");

    public Task ExpectTaskVisibleAsync(string title) =>
        Expect(page.GetByRole(AriaRole.List, new() { Name = "Tasks" })
            .GetByText(title, new() { Exact = true })).ToBeVisibleAsync();
}
