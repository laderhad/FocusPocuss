namespace FocusPocuss.Domain.Entities;

public class TaskItem : BaseAuditableEntity
{
    public const int MaximumNextActionLength = 500;
    public const int MaximumResumeNoteLength = 500;
    public const int MaximumWorkUrlLength = 2048;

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

    /// <summary>The step the user left for next time. Starting a session consumes it.</summary>
    public string? NextAction { get; private set; }

    public DateTimeOffset? NextActionUpdatedAtUtc { get; private set; }

    public string? ResumeNote { get; private set; }

    public string? WorkUrl { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    /// <summary>Changes with every step transition, so a stale tab cannot overwrite a newer step.</summary>
    public int Revision { get; private set; }

    /// <summary>Saves the user's own next step. Planning more work also reopens a finished task.</summary>
    public void PlanNextStep(string action, string? resumeNote, string? workUrl, DateTimeOffset updatedAtUtc)
    {
        SetNextAction(action, updatedAtUtc);
        ResumeNote = NullIfBlank(resumeNote);
        WorkUrl = NullIfBlank(workUrl);
        CompletedAtUtc = null;
    }

    /// <summary>Keeps an unfinished step ready after its session ends early.</summary>
    public void KeepUnfinishedStep(string action, DateTimeOffset updatedAtUtc)
    {
        EnsureOpen();
        SetNextAction(action, updatedAtUtc);
    }

    /// <summary>Hands the waiting step over to a new session.</summary>
    public void BeginStep()
    {
        EnsureOpen();
        ClearNextAction();
    }

    public void Complete(DateTimeOffset completedAtUtc)
    {
        if (CompletedAtUtc is not null) return;
        ClearNextAction();
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
    }

    private void SetNextAction(string action, DateTimeOffset updatedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        var trimmed = action.Trim();
        if (trimmed.Length > MaximumNextActionLength) throw new ArgumentOutOfRangeException(nameof(action));
        NextAction = trimmed;
        NextActionUpdatedAtUtc = updatedAtUtc.ToUniversalTime();
        Revision++;
    }

    private void ClearNextAction()
    {
        NextAction = null;
        NextActionUpdatedAtUtc = null;
        Revision++;
    }

    private void EnsureOpen()
    {
        if (CompletedAtUtc is not null) throw new InvalidOperationException("The task is already finished.");
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
