using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.UseCases;

public record ImportRunOutcome(
    string FileName,
    int RowCount,
    IReadOnlyList<ValidationIssue> Issues,
    bool Accepted,
    Guid? RunId)
{
    public int ErrorCount => Issues.Count(i => i.Severity == IssueSeverity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
}

/// <summary>
/// Parses, validates and persists a run file. Runs with zero error-severity
/// issues are accepted (status Validated); others are stored Imported with
/// their issues for review.
/// </summary>
public class ImportRunUseCase(
    IFileImporter importer,
    IFileValidator validator,
    IRunRepository runs,
    IAssayRepository assays,
    IQcRulesProvider rulesProvider,
    ILogger<ImportRunUseCase>? logger = null)
{
    private readonly ILogger<ImportRunUseCase> _log = logger ?? NullLogger<ImportRunUseCase>.Instance;

    public virtual async Task<ImportRunOutcome> ExecuteAsync(string filePath, CancellationToken ct = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _log.LogInformation("Import started. {Step}={FileName}", "Import", Path.GetFileName(filePath));

        var parsed = await importer.ParseAsync(filePath, ct);

        if (parsed.HasStructuralErrors)
        {
            _log.LogWarning(
                "Import rejected (structural errors). FileName={FileName} {Status} DurationMs={DurationMs}",
                Path.GetFileName(parsed.FileName), "Rejected", stopwatch.ElapsedMilliseconds);
            return new ImportRunOutcome(parsed.FileName, 0, parsed.StructuralIssues, false, null);
        }

        var issues = validator.Validate(parsed.Rows);

        // Error-severity issues (VAL-001..003, QC-005) block acceptance entirely.
        var hasErrors = issues.Any(i => i.Severity == IssueSeverity.Error);
        if (hasErrors)
        {
            _log.LogWarning(
                "Import rejected. {Status} RowCount={RowCount} ErrorCount={ErrorCount} WarningCount={WarningCount} DurationMs={DurationMs}",
                "Rejected", parsed.Rows.Count, issues.Count(i => i.Severity == IssueSeverity.Error),
                issues.Count(i => i.Severity == IssueSeverity.Warning), stopwatch.ElapsedMilliseconds);
            return new ImportRunOutcome(parsed.FileName, parsed.Rows.Count, issues, false, null);
        }

        var ruleset = await rulesProvider.GetCurrentAsync(ct);

        var run = new ProcessingRun
        {
            RunName = Path.GetFileNameWithoutExtension(parsed.FileName),
            SourceFileName = parsed.FileName,
            RulesetVersion = ruleset.Version,
            Status = RunStatus.Imported
        };

        foreach (var sampleGroup in parsed.Rows.GroupBy(r => r.SampleId))
        {
            run.Samples.Add(new Sample
            {
                RunId = run.RunId,
                SampleExternalId = sampleGroup.Key,
                SampleType = sampleGroup.First().SampleType
            });
        }

        var assayIds = await assays.EnsureAssaysAsync(
            parsed.Rows
                .GroupBy(r => r.ProteinId)
                .Select(g => (g.Key, g.First().ProteinName))
                .ToList(),
            ct);

        foreach (var row in parsed.Rows)
        {
            run.Measurements.Add(new Measurement
            {
                RunId = run.RunId,
                SampleId = run.Samples.First(s => s.SampleExternalId == row.SampleId).SampleId,
                AssayId = assayIds[row.ProteinId],
                RawValue = decimal.Parse(row.RawValue, NumberStyles.Number, CultureInfo.InvariantCulture),
                ExtensionControlValue = decimal.Parse(row.ExtensionControl, NumberStyles.Number, CultureInfo.InvariantCulture),
                PlateControlValue = decimal.Parse(row.PlateControl, NumberStyles.Number, CultureInfo.InvariantCulture),
                NormalizedValue = null
            });
        }

        await runs.AddAsync(run, ct);
        run.TransitionTo(RunStatus.Validated);
        await runs.SaveAsync(ct);

        stopwatch.Stop();
        _log.LogInformation(
            "Import completed. RunId={RunId} {Step}={StepValue} {Status} RowCount={RowCount} WarningCount={WarningCount} DurationMs={DurationMs}",
            run.RunId, "Import", Path.GetFileName(parsed.FileName), "Validated",
            parsed.Rows.Count, issues.Count(i => i.Severity == IssueSeverity.Warning),
            stopwatch.ElapsedMilliseconds);

        return new ImportRunOutcome(parsed.FileName, parsed.Rows.Count, issues, true, run.RunId);
    }
}
