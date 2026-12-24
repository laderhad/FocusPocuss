using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;

namespace FocusPocuss.Application.Tasks.Queries.GetTaskContinuation;

[Authorize]
public record GetTaskContinuationQuery : IRequest<TaskContinuationDto>;

public class GetTaskContinuationQueryHandler : IRequestHandler<GetTaskContinuationQuery, TaskContinuationDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    public GetTaskContinuationQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task<TaskContinuationDto> Handle(
        GetTaskContinuationQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _user.Id!;

        var activeSession = await _context.FocusSessions
            .AsNoTracking()
            .Include(session => session.TaskItem)
            .SingleOrDefaultAsync(
                session => session.UserId == userId
                    && session.CompletedAtUtc == null
                    && session.EndedEarlyAtUtc == null,
                cancellationToken);

        if (activeSession is not null)
        {
            return new TaskContinuationDto
            {
                Kind = TaskContinuationKind.ActiveSession,
                TaskId = activeSession.TaskItemId,
                OriginalInput = activeSession.TaskItem.OriginalInput,
                Action = activeSession.CurrentAction,
                DurationMinutes = activeSession.PlannedDurationMinutes,
                ResumeNote = activeSession.TaskItem.ResumeNote,
                WorkUrl = activeSession.TaskItem.WorkUrl,
                SessionId = activeSession.Id,
                StartedAtUtc = activeSession.StartedAtUtc
            };
        }

        // Ordered by when the step was left, not by when a task was added.
        var task = await _context.TaskItems
            .AsNoTracking()
            .Include(item => item.StartPlan)
            .Where(item => item.UserId == userId && item.NextAction != null && item.CompletedAtUtc == null)
            .OrderByDescending(item => item.NextActionUpdatedAtUtc)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (task is null)
        {
            return new TaskContinuationDto { Kind = TaskContinuationKind.None };
        }

        var latestSession = await _context.FocusSessions.GetLatestForTaskAsync(task.Id, cancellationToken);
        var step = TaskSteps.GetStartable(task, latestSession);

        return step is null
            ? new TaskContinuationDto { Kind = TaskContinuationKind.None }
            : new TaskContinuationDto
            {
                Kind = TaskContinuationKind.NextStep,
                TaskId = task.Id,
                OriginalInput = task.OriginalInput,
                Action = step.Action,
                DurationMinutes = step.DurationMinutes,
                ResumeNote = task.ResumeNote,
                WorkUrl = task.WorkUrl,
                TaskStartPlanId = task.StartPlan!.Id,
                Revision = task.Revision
            };
    }
}
