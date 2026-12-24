using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;

namespace FocusPocuss.Application.Tasks.Commands.CompleteTask;

[Authorize]
public record CompleteTaskCommand(int TaskId, int Revision) : IRequest<TaskDetailsDto>;

public class CompleteTaskCommandHandler : IRequestHandler<CompleteTaskCommand, TaskDetailsDto>
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IUser _user;

    public CompleteTaskCommandHandler(IApplicationDbContext context, TimeProvider timeProvider, IUser user)
    {
        _context = context;
        _timeProvider = timeProvider;
        _user = user;
    }

    public async Task<TaskDetailsDto> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await _context.TaskItems
            .Include(item => item.StartPlan)
            .SingleOrDefaultAsync(
                item => item.Id == request.TaskId && item.UserId == _user.Id,
                cancellationToken);

        Guard.Against.NotFound(request.TaskId, task);

        var latestSession = await _context.FocusSessions.GetLatestForTaskAsync(task.Id, cancellationToken);

        if (task.CompletedAtUtc is null)
        {
            if (latestSession is { IsActive: true } || request.Revision != task.Revision)
            {
                throw new ConflictException();
            }

            task.Complete(_timeProvider.GetUtcNow());
            await _context.SaveChangesAsync(cancellationToken);
        }

        return TaskDetailsDto.FromEntity(task, latestSession);
    }
}
