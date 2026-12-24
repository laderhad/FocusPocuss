using FocusPocuss.Application.Tasks;
using FocusPocuss.Application.Tasks.Commands.CompleteTask;
using FocusPocuss.Application.Tasks.Commands.CreateTask;
using FocusPocuss.Application.Tasks.Commands.CreateTaskStartPlan;
using FocusPocuss.Application.Tasks.Commands.PlanNextStep;
using FocusPocuss.Application.Tasks.Queries.GetTaskContinuation;
using FocusPocuss.Application.Tasks.Queries.GetTaskDetails;
using FocusPocuss.Application.Tasks.Queries.GetTasks;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FocusPocuss.Web.Endpoints;

public class Tasks : IEndpointGroup
{
    public static string? RoutePrefix => "/api/tasks";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();

        groupBuilder.MapGet(GetTasks);
        groupBuilder.MapGet(GetTaskContinuation, "continuation");
        groupBuilder.MapGet(GetTaskDetails, "{id:int}");
        groupBuilder.MapPost(CreateTask);
        groupBuilder.MapPut(CreateTaskStartPlan, "{id:int}/start-plan");
        groupBuilder.MapPut(PlanNextStep, "{id:int}/next-step");
        groupBuilder.MapPut(CompleteTask, "{id:int}/complete");
    }

    [EndpointSummary("Get captured tasks")]
    [EndpointDescription("Retrieves the current user's captured tasks, newest first.")]
    public static async Task<Ok<IReadOnlyList<TaskDto>>> GetTasks(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var tasks = await sender.Send(new GetTasksQuery(), cancellationToken);

        return TypedResults.Ok(tasks);
    }

    [EndpointSummary("Capture a task")]
    [EndpointDescription("Stores the current user's original task input without modifying it.")]
    public static async Task<Created<TaskDto>> CreateTask(
        ISender sender,
        CreateTaskCommand command,
        CancellationToken cancellationToken)
    {
        var task = await sender.Send(command, cancellationToken);

        return TypedResults.Created($"/api/tasks/{task.Id}", task);
    }

    [EndpointSummary("Get a captured task")]
    [EndpointDescription("Retrieves a captured task and its start plan for the current user.")]
    public static async Task<Ok<TaskDetailsDto>> GetTaskDetails(
        ISender sender,
        int id,
        CancellationToken cancellationToken)
    {
        var task = await sender.Send(new GetTaskDetailsQuery(id), cancellationToken);

        return TypedResults.Ok(task);
    }

    [EndpointSummary("Create a task start plan")]
    [EndpointDescription("Creates or returns the current user's single persisted start recommendation for a task.")]
    public static async Task<Ok<TaskStartPlanDto>> CreateTaskStartPlan(
        ISender sender,
        int id,
        CreateTaskStartPlanRequest request,
        CancellationToken cancellationToken)
    {
        var plan = await sender.Send(
            new CreateTaskStartPlanCommand(id, request.Language),
            cancellationToken);

        return TypedResults.Ok(plan);
    }

    [EndpointSummary("Get the work to continue")]
    [EndpointDescription("Returns the current user's open focus session, otherwise the step most recently left for later.")]
    public static async Task<Ok<TaskContinuationDto>> GetTaskContinuation(
        ISender sender,
        CancellationToken cancellationToken)
    {
        var continuation = await sender.Send(new GetTaskContinuationQuery(), cancellationToken);

        return TypedResults.Ok(continuation);
    }

    [EndpointSummary("Save a task's next step")]
    [EndpointDescription("Saves the user's own next step with an optional note and HTTPS work link. The link is never fetched.")]
    public static async Task<Ok<TaskDetailsDto>> PlanNextStep(
        ISender sender,
        int id,
        PlanNextStepRequest request,
        CancellationToken cancellationToken)
    {
        var task = await sender.Send(
            new PlanNextStepCommand(id, request.Action, request.ResumeNote, request.WorkUrl, request.Revision),
            cancellationToken);

        return TypedResults.Ok(task);
    }

    [EndpointSummary("Complete a task")]
    [EndpointDescription("Marks an owned task as finished, so it is no longer offered as work to continue.")]
    public static async Task<Ok<TaskDetailsDto>> CompleteTask(
        ISender sender,
        int id,
        CompleteTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await sender.Send(new CompleteTaskCommand(id, request.Revision), cancellationToken);

        return TypedResults.Ok(task);
    }
}

public sealed record CreateTaskStartPlanRequest(string Language);

public sealed record PlanNextStepRequest(string Action, string? ResumeNote, string? WorkUrl, int Revision);

public sealed record CompleteTaskRequest(int Revision);
