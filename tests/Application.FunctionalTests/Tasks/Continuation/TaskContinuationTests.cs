using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.FocusSessions;
using FocusPocuss.Application.FocusSessions.Commands.CompleteFocusSession;
using FocusPocuss.Application.FocusSessions.Commands.LeaveFocusSession;
using FocusPocuss.Application.FocusSessions.Commands.ReportDistraction;
using FocusPocuss.Application.FocusSessions.Commands.ResolveRecovery;
using FocusPocuss.Application.FocusSessions.Commands.StartFocusSession;
using FocusPocuss.Application.FocusSessions.Queries.GetFocusSession;
using FocusPocuss.Application.FocusSessions.Queries.GetFocusSessionHistory;
using FocusPocuss.Application.Behavior.Interventions;
using FocusPocuss.Application.Tasks;
using FocusPocuss.Application.Tasks.Commands.CompleteTask;
using FocusPocuss.Application.Tasks.Commands.CreateTask;
using FocusPocuss.Application.Tasks.Commands.CreateTaskStartPlan;
using FocusPocuss.Application.Tasks.Commands.PlanNextStep;
using FocusPocuss.Application.Tasks.Queries.GetTaskDetails;
using FocusPocuss.Application.Tasks.Queries.GetTasks;
using FocusPocuss.Domain.Entities;
using FocusPocuss.Domain.Enums;

namespace FocusPocuss.Application.FunctionalTests.Tasks.Continuation;

public class TaskContinuationTests : TestBase
{
    private const string NextStep = "Write a test for the open session.";

    [Test]
    public async Task ShouldNotOfferAFinishedStepAgain()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        await TestApp.SendAsync(new CompleteFocusSessionCommand(session.Id));

        (await GetTaskAsync(session.TaskId)).NextStep.ShouldBeNull();
        await Should.ThrowAsync<ConflictException>(() => TestApp.SendAsync(
            new StartFocusSessionCommand(session.TaskId, session.TaskStartPlanId)));
        (await TestApp.CountAsync<FocusSession>()).ShouldBe(1);
    }

    [Test]
    public async Task ShouldKeepTheAcceptedSmallerStepWhenLeavingEarly()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        TestApp.GetRecoveryActionPlanner().Result = new(RecoveryActionStatus.Ready, "Name the test.");
        var report = await TestApp.SendAsync(new ReportDistractionCommand(session.Id, DistractionReason.TaskTooDifficult));
        await TestApp.SendAsync(new ResolveRecoveryCommand(session.Id, report.Id, RecoveryResolution.ReturnToFocus));

        var left = await LeaveAsync(session);
        await LeaveAsync(session); // A retried request changes nothing.

        left.EndedEarlyAtUtc.ShouldNotBeNull();
        left.CompletedAtUtc.ShouldBeNull();
        var task = await GetTaskAsync(session.TaskId);
        task.NextStep!.Action.ShouldBe("Name the test.");
        task.CompletedAtUtc.ShouldBeNull();
        task.Revision.ShouldBe(2);

        var other = await StartNewTaskAsync("Something else");
        other.Id.ShouldNotBe(session.Id);
    }

    [Test]
    public async Task ShouldNotLeaveACompletedSession()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        await TestApp.SendAsync(new CompleteFocusSessionCommand(session.Id));

        await Should.ThrowAsync<ConflictException>(() => LeaveAsync(session));
    }

    [Test]
    public async Task ShouldRejectAStaleTabWithoutLosingTheNewerStep()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        await Should.ThrowAsync<ConflictException>(async () => await PlanAsync(await GetTaskAsync(session.TaskId), "During a session"));
        await TestApp.SendAsync(new CompleteFocusSessionCommand(session.Id));
        var stale = await GetTaskAsync(session.TaskId);
        var current = await PlanAsync(stale, NextStep);

        await Should.ThrowAsync<ConflictException>(() => PlanAsync(stale, "Old tab"));
        await Should.ThrowAsync<ConflictException>(() => TestApp.SendAsync(new CompleteTaskCommand(stale.Id, stale.Revision)));
        await Should.ThrowAsync<ConflictException>(() => TestApp.SendAsync(
            new StartFocusSessionCommand(session.TaskId, session.TaskStartPlanId, stale.Revision)));

        var task = await GetTaskAsync(session.TaskId);
        task.NextStep!.Action.ShouldBe(NextStep);
        task.Revision.ShouldBe(current.Revision);
    }

    [Test]
    public async Task ShouldStartOneSessionForSimultaneousClicks()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        await TestApp.SendAsync(new CompleteFocusSessionCommand(session.Id));
        var task = await PlanAsync(await GetTaskAsync(session.TaskId), NextStep);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => TestApp.SendAsync(
            new StartFocusSessionCommand(task.Id, session.TaskStartPlanId, task.Revision))));

        results.Select(result => result.Id).Distinct().Count().ShouldBe(1);
        results[0].Action.ShouldBe(NextStep);
        (await TestApp.CountAsync<FocusSession>()).ShouldBe(2);
    }

    [TestCase("http://example.com")]
    [TestCase("javascript:alert(1)")]
    [TestCase("example.com")]
    public async Task ShouldAcceptOnlyHttpsWorkLinks(string workUrl)
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await LeaveAsync(await StartNewTaskAsync("Fix the task list"));
        var task = await GetTaskAsync(session.TaskId);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(
            new PlanNextStepCommand(task.Id, NextStep, null, workUrl, task.Revision)));
    }

    private static Task<TaskDetailsDto> GetTaskAsync(int taskId) => TestApp.SendAsync(new GetTaskDetailsQuery(taskId));

    private static Task<TaskDetailsDto> PlanAsync(TaskDetailsDto task, string action)
        => TestApp.SendAsync(new PlanNextStepCommand(task.Id, action, null, null, task.Revision));

    private static Task<FocusSessionDto> LeaveAsync(FocusSessionDto session)
        => TestApp.SendAsync(new LeaveFocusSessionCommand(session.Id));

    private static async Task<FocusSessionDto> StartNewTaskAsync(string originalInput)
    {
        var (task, plan) = await CreateTaskAndPlanAsync(originalInput);
        return await TestApp.SendAsync(new StartFocusSessionCommand(task.Id, plan.Id));
    }

    private static async Task<(TaskDto Task, TaskStartPlanDto Plan)> CreateTaskAndPlanAsync(string originalInput)
    {
        var task = await TestApp.SendAsync(new CreateTaskCommand { OriginalInput = originalInput });
        return (task, await TestApp.SendAsync(new CreateTaskStartPlanCommand(task.Id, "en")));
    }
}
