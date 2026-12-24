using FocusPocuss.Application.Common.Exceptions;
using FocusPocuss.Application.Common.Interfaces;
using FocusPocuss.Application.Common.Security;

namespace FocusPocuss.Application.FocusSessions.Commands.LeaveFocusSession;

[Authorize]
public record LeaveFocusSessionCommand(int FocusSessionId) : IRequest<FocusSessionDto>;

public class LeaveFocusSessionCommandHandler : IRequestHandler<LeaveFocusSessionCommand, FocusSessionDto>
{
    private readonly IApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly IUser _user;

    public LeaveFocusSessionCommandHandler(IApplicationDbContext context, TimeProvider timeProvider, IUser user)
    {
        _context = context;
        _timeProvider = timeProvider;
        _user = user;
    }

    public async Task<FocusSessionDto> Handle(LeaveFocusSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _context.FocusSessions
            .Include(item => item.DistractionEvents)
            .Include(item => item.TaskItem)
            .SingleOrDefaultAsync(
                item => item.Id == request.FocusSessionId && item.UserId == _user.Id,
                cancellationToken);

        Guard.Against.NotFound(request.FocusSessionId, session);

        if (session.CompletedAtUtc is not null)
        {
            throw new ConflictException();
        }

        // A repeated request must not bring back a step that has moved on since.
        if (session.IsActive)
        {
            session.LeaveForLater(_timeProvider.GetUtcNow());
            await _context.SaveChangesAsync(cancellationToken);
        }

        return FocusSessionDto.FromEntity(session);
    }
}
