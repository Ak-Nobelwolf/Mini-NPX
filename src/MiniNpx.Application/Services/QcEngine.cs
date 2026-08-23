using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;
using MiniNpx.Domain.Rules;

namespace MiniNpx.Application.Services;

/// <summary>
/// Evaluates the configured QC ruleset against normalized measurements.
/// Pure and synchronous: returns findings, does not persist.
///
/// Threshold semantics:
///   QC-001 |log2(ExtensionControl / ReferenceExtensionControl)| &gt; T  -> WARN
///   QC-002 |log2(PlateControl / ReferencePlateControl)|       &gt; T  -> WARN
///   QC-003 |EducationalNpx|                                    &gt; T  -> WARN
///   QC-004 warned-measurement share per sample                 &gt; T  -> WARN (sample-level)
/// </summary>
public class QcEngine(NormalizationOptions options) : IQcEngine
{
    public IReadOnlyList<QcFinding> Evaluate(QcRuleset ruleset, IReadOnlyList<Measurement> measurements)
    {
        var findings = new List<QcFinding>();

        foreach (var rule in ruleset.Rules.Where(r => r.Enabled))
        {
            switch (rule.Code)
            {
                case "QC-001":
                    findings.AddRange(EvaluateDeviationRule(rule, measurements, m => m.ExtensionControlValue, options.ReferenceExtensionControl,
                        "extension control"));
                    break;
                case "QC-002":
                    findings.AddRange(EvaluateDeviationRule(rule, measurements, m => m.PlateControlValue, options.ReferencePlateControl,
                        "plate control"));
                    break;
                case "QC-003":
                    findings.AddRange(EvaluateRangeRule(rule, measurements));
                    break;
                case "QC-004":
                    findings.AddRange(EvaluateSampleWarnShare(rule, measurements));
                    break;
            }
        }

        return findings;
    }

    private static IEnumerable<QcFinding> EvaluateDeviationRule(
        QcRuleDefinition rule, IReadOnlyList<Measurement> measurements,
        Func<Measurement, decimal> controlOf, decimal reference, string label)
    {
        if (rule.Threshold is not { } tolerance)
        {
            yield break;
        }

        foreach (var m in measurements)
        {
            var deviation = Math.Abs(Math.Log2((double)(controlOf(m) / reference)));
            if (deviation > (double)tolerance)
            {
                yield return new QcFinding(
                    rule.Code,
                    m.MeasurementId,
                    null,
                    QcStatus.Warn,
                    controlOf(m),
                    $"{label} deviation {deviation:F3} exceeds tolerance {tolerance}.");
            }
        }
    }

    private static IEnumerable<QcFinding> EvaluateRangeRule(
        QcRuleDefinition rule, IReadOnlyList<Measurement> measurements)
    {
        if (rule.Threshold is not { } limit)
        {
            yield break;
        }

        foreach (var m in measurements)
        {
            if (m.NormalizedValue is { } npx && Math.Abs(npx) > limit)
            {
                yield return new QcFinding(
                    rule.Code,
                    m.MeasurementId,
                    null,
                    QcStatus.Warn,
                    npx,
                    $"Normalized value {npx:F3} outside display range ±{limit}.");
            }
        }
    }

    private static IEnumerable<QcFinding> EvaluateSampleWarnShare(
        QcRuleDefinition rule, IReadOnlyList<Measurement> measurements)
    {
        if (rule.Threshold is not { } maxShare)
        {
            yield break;
        }

        foreach (var group in measurements.GroupBy(m => m.SampleId))
        {
            var total = group.Count();
            if (total == 0)
            {
                continue;
            }

            // A measurement counts as warned here when its NPX magnitude exceeds 1;
            // engine-local approximation of "carries a warning-level signal".
            var warned = group.Count(m => m.NormalizedValue is { } v && Math.Abs(v) > 1m);
            var share = (decimal)warned / total;

            if (share > maxShare)
            {
                yield return new QcFinding(
                    rule.Code,
                    null,
                    group.Key,
                    QcStatus.Warn,
                    share,
                    $"Sample has {warned}/{total} warned measurements ({share:P0} > threshold {maxShare:P0}).");
            }
        }
    }
}
