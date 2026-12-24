using FocusPocuss.Domain.Entities;

namespace FocusPocuss.Application.Tasks.Commands.PlanNextStep;

public class PlanNextStepCommandValidator : AbstractValidator<PlanNextStepCommand>
{
    public PlanNextStepCommandValidator()
    {
        RuleFor(command => command.TaskId)
            .GreaterThan(0);

        RuleFor(command => command.Action)
            .NotEmpty()
            .MaximumLength(TaskItem.MaximumNextActionLength);

        RuleFor(command => command.ResumeNote)
            .MaximumLength(TaskItem.MaximumResumeNoteLength);

        RuleFor(command => command.WorkUrl)
            .MaximumLength(TaskItem.MaximumWorkUrlLength)
            .Must(BeHttpsUrl)
            .WithMessage("The work link must be an HTTPS address.")
            .When(command => !string.IsNullOrWhiteSpace(command.WorkUrl));
    }

    private static bool BeHttpsUrl(string? value)
        => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
