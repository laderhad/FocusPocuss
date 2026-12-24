using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;
using FocusPocuss.Application.Tasks;
using FocusPocuss.Domain.Entities;

namespace FocusPocuss.Application.FocusSessions.Commands.StartFocusSession;

[Authorize]
public record StartFocusSessionCommand(
    int TaskId,
    int TaskStartPlanId,
    int? TaskRevision = null) : IRequest<FocusSessionDto>;

public class StartFocusSessionCommandHandler : IRequestHandler<StartFocusSessionCommand, FocusSessionDto>
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IUser _user;

    public StartFocusSessionCommandHandler(
        IApplicationDbContext context,
        TimeProvider timeProvider,
        IUser user)
    {
        _context = context;
        _timeProvider = timeProvider;
        _user = user;
    }

    public async Task<FocusSessionDto> Handle(
        StartFocusSessionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _user.Id!;
        var task = await _context.TaskItems
            .Include(item => item.StartPlan)
            .SingleOrDefaultAsync(
                item => item.Id == request.TaskId && item.UserId == userId,
                cancellationToken);

        Guard.Against.NotFound(request.TaskId, task);

        var startPlan = task.StartPlan?.Id == request.TaskStartPlanId ? task.StartPlan : null;
        Guard.Against.NotFound(request.TaskStartPlanId, startPlan);

        var latestSession = await _context.FocusSessions.GetLatestForTaskAsync(task.Id, cancellationToken);

        // Read last: a session that a simultaneous click has just started must be found here,
        // not mistaken for a conflict below.
        var activeSession = await GetActiveSessionAsync(userId, cancellationToken);
        if (activeSession is not null)
        {
            return FocusSessionDto.FromEntity(activeSession);
        }

        // The user pressed start on a step that another tab has since changed.
        if (request.TaskRevision is { } revision && revision != task.Revision)
        {
            throw new ConflictException();
        }

        var step = TaskSteps.GetStartable(task, latestSession) ?? throw new ConflictException();

        var session = new FocusSession(
            userId,
            task.Id,
            startPlan.Id,
            step.Action,
            step.DurationMinutes,
            _timeProvider.GetUtcNow());

        // Saved together with the session: if the session is not created, the step stays.
        task.BeginStep();
        _context.FocusSessions.Add(session);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return FocusSessionDto.FromEntity(session);
        }
        catch (DbUpdateException)
        {
            var concurrentSession = await GetActiveSessionAsync(userId, cancellationToken);
            if (concurrentSession is not null)
            {
                return FocusSessionDto.FromEntity(concurrentSession);
            }

            throw;
        }
    }

    private Task<FocusSession?> GetActiveSessionAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        return _context.FocusSessions
            .Include(session => session.DistractionEvents)
            .AsNoTracking()
            .SingleOrDefaultAsync(
                session => session.UserId == userId && session.CompletedAtUtc == null && session.EndedEarlyAtUtc == null,
                cancellationToken);
    }
}
