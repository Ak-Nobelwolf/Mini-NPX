using MiniNpx.Application.DTOs;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.Interfaces;

public interface IQcRulesProvider
{
    Task<QcRuleset> GetCurrentAsync(CancellationToken ct = default);
}

/// <summary>
/// A single evaluation outcome produced by the QC engine, before persistence.
/// Exactly one of <see cref="MeasurementId"/> / <see cref="SampleId"/> is set.
/// </summary>
public record QcFinding(
    string RuleCode,
    Guid? MeasurementId,
    Guid? SampleId,
    QcStatus Status,
    decimal? ObservedValue,
    string Message);

public interface IQcEngine
{
    IReadOnlyList<QcFinding> Evaluate(QcRuleset ruleset, IReadOnlyList<Domain.Entities.Measurement> measurements);
}
