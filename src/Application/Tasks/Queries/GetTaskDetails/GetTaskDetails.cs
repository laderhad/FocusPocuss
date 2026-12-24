using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;

namespace FocusPocuss.Application.Tasks.Queries.GetTaskDetails;

[Authorize]
public record GetTaskDetailsQuery(int TaskId) : IRequest<TaskDetailsDto>;

public class GetTaskDetailsQueryHandler : IRequestHandler<GetTaskDetailsQuery, TaskDetailsDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IUser _user;

    public GetTaskDetailsQueryHandler(IApplicationDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task<TaskDetailsDto> Handle(
        GetTaskDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var task = await _context.TaskItems
            .AsNoTracking()
            .Include(item => item.StartPlan)
            .SingleOrDefaultAsync(
                item => item.Id == request.TaskId && item.UserId == _user.Id,
                cancellationToken);

        Guard.Against.NotFound(request.TaskId, task);

        var latestSession = await _context.FocusSessions.GetLatestForTaskAsync(task.Id, cancellationToken);

        return TaskDetailsDto.FromEntity(task, latestSession);
    }
}
