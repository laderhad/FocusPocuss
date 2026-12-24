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
using FocusPocuss.Application.Tasks.Queries.GetTaskContinuation;
using FocusPocuss.Application.Tasks.Queries.GetTaskDetails;
using FocusPocuss.Application.Tasks.Queries.GetTasks;
using FocusPocuss.Domain.Entities;
using FocusPocuss.Domain.Enums;

namespace FocusPocuss.Application.FunctionalTests.Tasks.Continuation;

public class TaskContinuationTests : TestBase
{
    private const string NextStep = "Write a test for the open session.";

    [Test]
    public async Task ShouldDenyAnonymousUser()
    {
        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new GetTaskContinuationQuery()));
        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new PlanNextStepCommand(1, NextStep, null, null, 0)));
        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new CompleteTaskCommand(1, 0)));
        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new LeaveFocusSessionCommand(1)));
    }

    [Test]
    public async Task ShouldContinueWithTheStepLeftAfterAFinishedOneWithoutAI()
    {
        await TestApp.RunAsDefaultUserAsync();
        var first = await StartNewTaskAsync("Fix the task list");
        await TestApp.SendAsync(new CompleteFocusSessionCommand(first.Id));
        TestApp.GetTaskStartPlanner().Requests.Clear();
        var finished = await GetTaskAsync(first.TaskId);
        await TestApp.SendAsync(new PlanNextStepCommand(
            first.TaskId, $" {NextStep} ", "B was opened instead of A.", "https://example.com/pull/1", finished.Revision));

        var continuation = await TestApp.SendAsync(new GetTaskContinuationQuery());
        continuation.Kind.ShouldBe(TaskContinuationKind.NextStep);
        continuation.Action.ShouldBe(NextStep);
        continuation.ResumeNote.ShouldBe("B was opened instead of A.");
        continuation.WorkUrl.ShouldBe("https://example.com/pull/1");

        var second = await TestApp.SendAsync(new StartFocusSessionCommand(
            continuation.TaskId!.Value, continuation.TaskStartPlanId!.Value, continuation.Revision));

        second.Id.ShouldNotBe(first.Id);
        second.Action.ShouldBe(NextStep);
        second.PlannedDurationMinutes.ShouldBe(first.PlannedDurationMinutes);
        var history = await TestApp.SendAsync(new GetFocusSessionHistoryQuery());
        history.Select(item => item.Action).ShouldBe([NextStep, first.Action]);
        TestApp.GetTaskStartPlanner().Requests.ShouldBeEmpty();

        // The step was consumed; the note and link stay with the task.
        var task = await TestApp.FindAsync<TaskItem>(first.TaskId);
        task!.NextAction.ShouldBeNull();
        task.WorkUrl.ShouldBe("https://example.com/pull/1");
    }

    [Test]
    public async Task ShouldNotOfferAFinishedStepAgain()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        await TestApp.SendAsync(new CompleteFocusSessionCommand(session.Id));

        (await GetTaskAsync(session.TaskId)).NextStep.ShouldBeNull();
        (await TestApp.SendAsync(new GetTaskContinuationQuery())).Kind.ShouldBe(TaskContinuationKind.None);
        await Should.ThrowAsync<ConflictException>(() => TestApp.SendAsync(
            new StartFocusSessionCommand(session.TaskId, session.TaskStartPlanId)));
        (await TestApp.CountAsync<FocusSession>()).ShouldBe(1);
    }

    [Test]
    public async Task ShouldKeepTheOpenSessionFirstWhenATaskIsAdded()
    {
        await TestApp.RunAsDefaultUserAsync();
        await LeaveAsync(await StartNewTaskAsync("Older work"));
        var open = await StartNewTaskAsync("Open work");
        var report = await TestApp.SendAsync(new ReportDistractionCommand(open.Id, DistractionReason.TaskTooDifficult));
        await TestApp.SendAsync(new CreateTaskCommand { OriginalInput = "Just added" });

        var continuation = await TestApp.SendAsync(new GetTaskContinuationQuery());

        continuation.Kind.ShouldBe(TaskContinuationKind.ActiveSession);
        continuation.SessionId.ShouldBe(open.Id);
        continuation.OriginalInput.ShouldBe("Open work");
        (await TestApp.SendAsync(new GetFocusSessionQuery(open.Id))).PendingRecovery!.Id.ShouldBe(report.Id);
    }

    [Test]
    public async Task ShouldNotOfferATaskThatWasOnlyAdded()
    {
        await TestApp.RunAsDefaultUserAsync();
        await CreateTaskAndPlanAsync("Just added");

        (await TestApp.SendAsync(new GetTaskContinuationQuery())).Kind.ShouldBe(TaskContinuationKind.None);
    }

    [Test]
    public async Task ShouldOfferTheMostRecentlyLeftStep()
    {
        await TestApp.RunAsDefaultUserAsync();
        var newer = await CreateTaskAndPlanAsync("Added first, left last");
        await LeaveAsync(await StartNewTaskAsync("Added last, left first"));
        await LeaveAsync(await TestApp.SendAsync(new StartFocusSessionCommand(newer.Task.Id, newer.Plan.Id)));

        (await TestApp.SendAsync(new GetTaskContinuationQuery())).TaskId.ShouldBe(newer.Task.Id);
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
    public async Task ShouldKeepTheStepWhenATiredUserEndsTheSession()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await StartNewTaskAsync("Fix the task list");
        var report = await TestApp.SendAsync(new ReportDistractionCommand(session.Id, DistractionReason.Tired));
        await TestApp.SendAsync(new ResolveRecoveryCommand(session.Id, report.Id, RecoveryResolution.EndSession));

        (await TestApp.SendAsync(new GetTaskContinuationQuery())).Action.ShouldBe(session.Action);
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

        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => TestApp.SendAsync(
            new StartFocusSessionCommand(task.Id, session.TaskStartPlanId, task.Revision))));

        results.Select(result => result.Id).Distinct().Count().ShouldBe(1);
        results[0].Action.ShouldBe(NextStep);
        (await TestApp.CountAsync<FocusSession>()).ShouldBe(2);
    }

    [Test]
    public async Task ShouldStopOfferingAFinishedTaskUntilANewStepReopensIt()
    {
        await TestApp.RunAsDefaultUserAsync();
        var session = await LeaveAsync(await StartNewTaskAsync("Fix the task list"));
        var task = await GetTaskAsync(session.TaskId);

        var finished = await TestApp.SendAsync(new CompleteTaskCommand(task.Id, task.Revision));

        finished.CompletedAtUtc.ShouldNotBeNull();
        finished.NextStep.ShouldBeNull();
        (await TestApp.SendAsync(new GetTaskContinuationQuery())).Kind.ShouldBe(TaskContinuationKind.None);
        (await TestApp.SendAsync(new GetTasksQuery())).Single().CompletedAtUtc.ShouldNotBeNull();
        await Should.ThrowAsync<ConflictException>(() => TestApp.SendAsync(
            new StartFocusSessionCommand(session.TaskId, session.TaskStartPlanId)));

        var reopened = await PlanAsync(finished, NextStep);
        reopened.CompletedAtUtc.ShouldBeNull();
        reopened.NextStep!.Action.ShouldBe(NextStep);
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

    [Test]
    public async Task ShouldRejectAnotherUsersWork()
    {
        await TestApp.RunAsUserAsync("other@local", "Testing1234!", []);
        var session = await StartNewTaskAsync("Other user's task");
        var task = await GetTaskAsync(session.TaskId);

        await TestApp.RunAsDefaultUserAsync();

        await Should.ThrowAsync<NotFoundException>(() => LeaveAsync(session));
        await Should.ThrowAsync<NotFoundException>(() => PlanAsync(task, NextStep));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new CompleteTaskCommand(task.Id, task.Revision)));
        (await TestApp.SendAsync(new GetTaskContinuationQuery())).Kind.ShouldBe(TaskContinuationKind.None);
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
