namespace FocusPocuss.Application.Tasks;

public enum TaskContinuationKind
{
    None,
    ActiveSession,
    NextStep
}

public sealed class TaskContinuationDto
{
    public TaskContinuationKind Kind { get; init; }

    public int? TaskId { get; init; }

    public string? OriginalInput { get; init; }

    public string? Action { get; init; }

    public int? DurationMinutes { get; init; }

    public string? ResumeNote { get; init; }

    public string? WorkUrl { get; init; }

    /// <summary>Set for an open session.</summary>
    public int? SessionId { get; init; }

    /// <summary>Set for an open session.</summary>
    public DateTimeOffset? StartedAtUtc { get; init; }

    /// <summary>Set for a waiting step, to start it.</summary>
    public int? TaskStartPlanId { get; init; }

    /// <summary>Set for a waiting step, to start it.</summary>
    public int? Revision { get; init; }
}
