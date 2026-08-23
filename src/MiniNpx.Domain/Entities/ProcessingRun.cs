using MiniNpx.Domain.Enums;

namespace MiniNpx.Domain.Entities;

public class ProcessingRun
{
    public static readonly IReadOnlyDictionary<RunStatus, RunStatus[]> AllowedTransitions =
        new Dictionary<RunStatus, RunStatus[]>
        {
            [RunStatus.Imported] = [RunStatus.Validated],
            [RunStatus.Validated] = [RunStatus.Processed],
            [RunStatus.Processed] = [RunStatus.Completed, RunStatus.QcFailed],
            [RunStatus.QcFailed] = [],
            [RunStatus.Completed] = []
        };

    public Guid RunId { get; set; } = Guid.CreateVersion7();

    public string RunName { get; set; } = default!;
    public string SourceFileName { get; set; } = default!;
    public RunStatus Status { get; set; } = RunStatus.Imported;
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public string RulesetVersion { get; set; } = default!;

    // Navigation properties
    public ICollection<Sample> Samples { get; set; } = [];
    public ICollection<Measurement> Measurements { get; set; } = [];
    public ICollection<QcResult> QcResults { get; set; } = [];
    public ICollection<ProcessingEvent> Events { get; set; } = [];

    public bool CanTransitionTo(RunStatus next) =>
        AllowedTransitions[Status].Contains(next);

    public void TransitionTo(RunStatus next)
    {
        if (!CanTransitionTo(next))
        {
            throw new InvalidOperationException(
                $"Illegal run status transition: {Status} -> {next}.");
        }

        Status = next;
    }
}
