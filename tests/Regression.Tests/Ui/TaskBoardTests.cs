using NUnit.Framework;

namespace Regression.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class TaskBoardTests : UiTestBase
{
    protected override bool ReuseSignIn => true;

    [Test, Category("UI"), Category("Regression")]
    public async Task AuthenticatedMemberCanCreateATask()
    {
        var board = new TaskBoard(Page);
        var title = $"UI regression {Guid.NewGuid():N}";
        await board.OpenAsync();
        await board.AddAsync(title);
        await board.ExpectSavedMessageAsync();
        await board.OpenAsync();
        await board.ExpectTaskVisibleAsync(title);
    }
}
