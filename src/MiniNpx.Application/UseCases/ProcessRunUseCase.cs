using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.UseCases;

public record ProcessRunOutcome(
    Guid RunId,
    RunStatus FinalStatus,
    int MeasurementsProcessed,
    int WarnCount,
    int FailCount);

/// <summary>
/// Normalizes all measurements of a validated run, evaluates the current QC
/// ruleset, persists results/events and advances the run status.
/// </summary>
public class ProcessRunUseCase(
    IRunRepository runs,
    IQcRuleRepository qcRules,
    INormalizationService normalizer,
    IQcEngine qcEngine,
    IQcRulesProvider rulesProvider,
    ILogger<ProcessRunUseCase>? logger = null)
{
    private readonly ILogger<ProcessRunUseCase> _log = logger ?? NullLogger<ProcessRunUseCase>.Instance;

    public virtual async Task<ProcessRunOutcome> ExecuteAsync(Guid runId, CancellationToken ct = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _log.LogInformation("Processing started. RunId={RunId} {Step}={StepValue}", runId, "Processing", "Started");

        var run = await runs.GetForProcessingAsync(runId, ct)
                  ?? throw new InvalidOperationException($"Run {runId} not found.");

        if (run.Status != RunStatus.Validated)
        {
            throw new InvalidOperationException(
                $"Run {runId} must be Validated to process (current status: {run.Status}).");
        }

        var startedAt = DateTime.UtcNow;
        var measurements = run.Measurements.ToList();

        await runs.AddEventsAsync([new ProcessingEvent
        {
            RunId = run.RunId,
            Timestamp = startedAt,
            Step = ProcessingStep.Normalization,
            Status = "Started",
            Message = $"Normalizing {measurements.Count} measurement(s)."
        }], ct);

        normalizer.Normalize(measurements);

        var ruleset = await rulesProvider.GetCurrentAsync(ct);
        var ruleIds = await qcRules.EnsureRulesAsync(ruleset, ct);
        var findings = qcEngine.Evaluate(ruleset, measurements);

        var results = findings
            .Where(f => ruleIds.ContainsKey(f.RuleCode))
            .Select(f => new QcResult
            {
                RunId = run.RunId,
                MeasurementId = f.MeasurementId,
                RuleId = ruleIds[f.RuleCode],
                Status = f.Status,
                ObservedValue = f.ObservedValue,
                Message = f.Message
            })
            .ToList();

        await runs.AddQcResultsAsync(run.RunId, results, ct);

        var failCount = results.Count(r => r.Status == QcStatus.Fail);
        var warnCount = results.Count(r => r.Status == QcStatus.Warn);

        // Processed first (legal transition), then QcFailed when blocking errors exist.
        run.TransitionTo(RunStatus.Processed);
        run.ProcessedAt = DateTime.UtcNow;

        if (failCount > 0)
        {
            run.TransitionTo(RunStatus.QcFailed);
        }

        await runs.AddEventsAsync(
        [
            new ProcessingEvent
            {
                RunId = run.RunId,
                Timestamp = DateTime.UtcNow,
                Step = ProcessingStep.QcEvaluation,
                Status = failCount > 0 ? "Failed" : "Completed",
                Message =
                    $"Ruleset {ruleset.Version}: {results.Count} finding(s), {warnCount} warning(s), {failCount} failure(s)."
            }
        ], ct);

        await runs.SaveAsync(ct);

        stopwatch.Stop();
        _log.LogInformation(
            "Processing completed. RunId={RunId} {Step}={StepValue} {Status} MeasurementsProcessed={MeasurementsProcessed} WarnCount={WarnCount} FailCount={FailCount} DurationMs={DurationMs}",
            run.RunId, "Processing", "Completed", run.Status,
            measurements.Count, warnCount, failCount, stopwatch.ElapsedMilliseconds);

        return new ProcessRunOutcome(
            run.RunId,
            run.Status,
            measurements.Count,
            warnCount,
            failCount);
    }
}
