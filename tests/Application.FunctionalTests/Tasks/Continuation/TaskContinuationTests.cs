using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.FocusSessions;
using FocusPocuss.Application.FocusSessions.Commands.CompleteFocusSession;
using FocusPocuss.Application.FocusSessions.Commands.ReportDistraction;
using FocusPocuss.Application.FocusSessions.Commands.ResolveRecovery;
using FocusPocuss.Application.FocusSessions.Commands.StartFocusSession;
using FocusPocuss.Application.FocusSessions.Queries.GetFocusSession;
using FocusPocuss.Application.FocusSessions.Queries.GetFocusSessionHistory;
using FocusPocuss.Application.Behavior.Interventions;
using FocusPocuss.Application.Tasks;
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

    private static Task<TaskDetailsDto> GetTaskAsync(int taskId) => TestApp.SendAsync(new GetTaskDetailsQuery(taskId));

    private static Task<TaskDetailsDto> PlanAsync(TaskDetailsDto task, string action)
        => TestApp.SendAsync(new PlanNextStepCommand(task.Id, action, null, null, task.Revision));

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
