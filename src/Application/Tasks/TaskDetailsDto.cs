using FocusPocuss.Domain.Entities;

namespace FocusPocuss.Application.Tasks;

public sealed class TaskDetailsDto
{
    public int Id { get; init; }

    public required string OriginalInput { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public TaskStartPlanDto? StartPlan { get; init; }

    /// <summary>The step a new session would start with, or null when the user has to choose one.</summary>
    public TaskStepDto? NextStep { get; init; }

    public string? ResumeNote { get; init; }

    public string? WorkUrl { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }

    public int? ActiveSessionId { get; init; }

    public int? LatestSessionId { get; init; }

    /// <summary>Send this back with a change, so a stale tab cannot overwrite a newer step.</summary>
    public int Revision { get; init; }

    internal static TaskDetailsDto FromEntity(TaskItem task, FocusSession? latestSession)
    {
        var plan = task.StartPlan;

        return new TaskDetailsDto
        {
            Id = task.Id,
            OriginalInput = task.OriginalInput,
            CreatedAt = task.Created,
            StartPlan = plan is null
                ? null
                : new TaskStartPlanDto
                {
                    Id = plan.Id,
                    Message = plan.Message,
                    NextAction = plan.NextAction,
                    SuggestedDurationMinutes = plan.SuggestedDurationMinutes,
                    CreatedAt = plan.Created
                },
            NextStep = TaskSteps.GetStartable(task, latestSession),
            ResumeNote = task.ResumeNote,
            WorkUrl = task.WorkUrl,
            CompletedAtUtc = task.CompletedAtUtc,
            ActiveSessionId = latestSession is { IsActive: true } ? latestSession.Id : null,
            LatestSessionId = latestSession?.Id,
            Revision = task.Revision
        };
    }
}

public sealed record TaskStepDto(string Action, int DurationMinutes);
