namespace FocusPocuss.Domain.Entities;

public class TaskItem : BaseAuditableEntity
{
    public const int MaximumNextActionLength = 500;

    private TaskItem()
    {
    }

    public TaskItem(string userId, string originalInput)
    {
        UserId = userId;
        OriginalInput = originalInput;
    }

    public string UserId { get; private set; } = string.Empty;

    public string OriginalInput { get; private set; } = string.Empty;

    public TaskStartPlan? StartPlan { get; private set; }

    /// <summary>The step the user wants to do next, or null when none has been chosen.</summary>
    public string? NextAction { get; private set; }

    public void PlanNextStep(string action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);

        var trimmed = action.Trim();
        if (trimmed.Length > MaximumNextActionLength)
        {
            throw new ArgumentOutOfRangeException(nameof(action));
        }

        NextAction = trimmed;
    }
}
