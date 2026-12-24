namespace FocusPocuss.Application.FocusSessions.Commands.LeaveFocusSession;

public class LeaveFocusSessionCommandValidator : AbstractValidator<LeaveFocusSessionCommand>
{
    public LeaveFocusSessionCommandValidator()
    {
        RuleFor(command => command.FocusSessionId)
            .GreaterThan(0);
    }
}
