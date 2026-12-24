using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;

namespace FocusPocuss.Application.Tasks.Commands.PlanNextStep;

[Authorize]
public record PlanNextStepCommand(
    int TaskId,
    string Action,
    string? ResumeNote,
    string? WorkUrl,
    int Revision) : IRequest<TaskDetailsDto>;

public class PlanNextStepCommandHandler : IRequestHandler<PlanNextStepCommand, TaskDetailsDto>
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IUser _user;

    public PlanNextStepCommandHandler(IApplicationDbContext context, TimeProvider timeProvider, IUser user)
    {
        _context = context;
        _timeProvider = timeProvider;
        _user = user;
    }

    public async Task<TaskDetailsDto> Handle(PlanNextStepCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.TaskItems
            .Include(item => item.StartPlan)
            .SingleOrDefaultAsync(
                item => item.Id == request.TaskId && item.UserId == _user.Id,
                cancellationToken);

        Guard.Against.NotFound(request.TaskId, task);

        var latestSession = await _context.FocusSessions.GetLatestForTaskAsync(task.Id, cancellationToken);

        // Every session start changes the revision, so a match also proves that the
        // session this step follows is still the task's latest one.
        if (task.StartPlan is null || latestSession is { IsActive: true } || request.Revision != task.Revision)
        {
            throw new ConflictException();
        }

        task.PlanNextStep(request.Action, request.ResumeNote, request.WorkUrl, _timeProvider.GetUtcNow());

        await _context.SaveChangesAsync(cancellationToken);

        return TaskDetailsDto.FromEntity(task, latestSession);
    }
}
