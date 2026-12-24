using FocusPocuss.Domain.Entities;

namespace FocusPocuss.Application.Tasks;

/// <summary>
/// The single place that decides which step a task would start with. Reading a task and
/// starting a session both use it, so the step on screen is the step that starts.
/// </summary>
internal static class TaskSteps
{
    public static TaskStepDto? GetStartable(TaskItem task, FocusSession? latestSession)
    {
        if (task.StartPlan is null || task.CompletedAtUtc is not null || latestSession is { IsActive: true })
        {
            return null;
        }

        // The start plan only covers the first session. Once work has begun, repeating it
        // would offer a finished step again, so the user has to leave or write the next one.
        var action = task.NextAction ?? (latestSession is null ? task.StartPlan.NextAction : null);

        return action is null
            ? null
            : new TaskStepDto(action, latestSession?.PlannedDurationMinutes ?? task.StartPlan.SuggestedDurationMinutes);
    }

    public static Task<FocusSession?> GetLatestForTaskAsync(
        this IQueryable<FocusSession> sessions,
        int taskId,
        CancellationToken cancellationToken)
    {
        return sessions
            .AsNoTracking()
            .Where(session => session.TaskItemId == taskId)
            .OrderByDescending(session => session.StartedAtUtc)
            .ThenByDescending(session => session.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
