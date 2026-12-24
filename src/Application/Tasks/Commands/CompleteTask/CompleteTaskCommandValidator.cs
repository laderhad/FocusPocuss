namespace FocusPocuss.Application.Tasks.Commands.CompleteTask;

public class CompleteTaskCommandValidator : AbstractValidator<CompleteTaskCommand>
{
    public CompleteTaskCommandValidator()
    {
        RuleFor(command => command.TaskId)
            .GreaterThan(0);
    }
}
