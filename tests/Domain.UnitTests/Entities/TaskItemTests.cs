using FocusPocuss.Domain.Entities;
using NUnit.Framework;
using Shouldly;

namespace FocusPocuss.Domain.UnitTests.Entities;

public class TaskItemTests
{
    [Test]
    public void ShouldHaveNoNextStepWhenCreated()
    {
        CreateTask().NextAction.ShouldBeNull();
    }

    [Test]
    public void ShouldKeepTheLatestNextStepWithoutChangingTheOriginalInput()
    {
        var task = CreateTask();

        task.PlanNextStep("Reproduce the bug once.", null, null, DateTimeOffset.UtcNow);
        task.PlanNextStep("  Write a failing test.  ", null, null, DateTimeOffset.UtcNow);

        task.NextAction.ShouldBe("Write a failing test.");
        task.OriginalInput.ShouldBe("Fix the login bug");
    }

    [TestCase("")]
    [TestCase("   ")]
    public void ShouldRejectAnEmptyNextStep(string action)
    {
        Should.Throw<ArgumentException>(() => CreateTask().PlanNextStep(action, null, null, DateTimeOffset.UtcNow));
    }

    [Test]
    public void ShouldRejectANextStepThatIsTooLong()
    {
        var action = new string('a', TaskItem.MaximumNextActionLength + 1);

        Should.Throw<ArgumentOutOfRangeException>(() => CreateTask().PlanNextStep(action, null, null, DateTimeOffset.UtcNow));
    }

    private static TaskItem CreateTask() => new("user-id", "Fix the login bug");
}
