using MiniNpx.Application.DTOs;
using MiniNpx.Application.Services;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;
using MiniNpx.Domain.Rules;

namespace MiniNpx.Application.Tests;

public class QcEngineTests
{
    private static readonly NormalizationOptions Options = new();

    private static QcRuleset Ruleset(params QcRuleDefinition[] defs) =>
        new("v1", defs);

    private static Measurement Measurement(
        decimal raw = 1000m, decimal ext = 1000m, decimal plate = 1000m,
        decimal? npx = null, Guid? sampleId = null)
    {
        var m = new Measurement
        {
            RawValue = raw,
            ExtensionControlValue = ext,
            PlateControlValue = plate,
            NormalizedValue = npx,
            SampleId = sampleId ?? Guid.NewGuid()
        };
        return m;
    }

    [Fact]
    public void ExtensionDeviationOutsideTolerance_ShouldWarn()
    {
        // log2(2000/1000) = 1 > 0.3 tolerance
        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(new QcRuleDefinition("QC-001", RuleSeverity.Warning, 0.3m)),
            [Measurement(ext: 2000m)]);

        var f = Assert.Single(findings);
        Assert.Equal(QcStatus.Warn, f.Status);
        Assert.NotNull(f.MeasurementId);
    }

    [Fact]
    public void PlateDeviationOutsideTolerance_ShouldWarn()
    {
        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(new QcRuleDefinition("QC-002", RuleSeverity.Warning, 0.3m)),
            [Measurement(plate: 500m)]);

        Assert.Single(findings);
        Assert.Equal("QC-002", findings[0].RuleCode);
    }

    [Fact]
    public void NpxOutsideDisplayRange_ShouldWarn()
    {
        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(new QcRuleDefinition("QC-003", RuleSeverity.Warning, 3.0m)),
            [Measurement(npx: 5.2m), Measurement(npx: 0.5m)]);

        var f = Assert.Single(findings);
        Assert.Equal("QC-003", f.RuleCode);
        Assert.Equal(5.2m, f.ObservedValue);
    }

    [Fact]
    public void SampleWithManyWarnings_ShouldWarn_QC004()
    {
        var sample = Guid.NewGuid();
        var measurements = new[]
        {
            Measurement(npx: 4m, sampleId: sample),
            Measurement(npx: -4m, sampleId: sample),
            Measurement(npx: 0.1m, sampleId: sample)
        };

        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(new QcRuleDefinition("QC-004", RuleSeverity.Warning, 0.5m)),
            measurements);

        var f = Assert.Single(findings);
        Assert.Null(f.MeasurementId);
        Assert.Equal(sample, f.SampleId);
        Assert.Contains("2/3", f.Message);
    }

    [Fact]
    public void CleanMeasurements_ProduceNoFindings()
    {
        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(
                new QcRuleDefinition("QC-001", RuleSeverity.Warning, 0.3m),
                new QcRuleDefinition("QC-002", RuleSeverity.Warning, 0.3m),
                new QcRuleDefinition("QC-003", RuleSeverity.Warning, 3.0m),
                new QcRuleDefinition("QC-004", RuleSeverity.Warning, 0.5m)),
            [
                Measurement(raw: 1100m, ext: 1000m, plate: 1000m, npx: 0.13m),
                Measurement(raw: 900m, ext: 1000m, plate: 1000m, npx: -0.15m)
            ]);

        Assert.Empty(findings);
    }

    [Fact]
    public void DisabledRules_AreSkipped()
    {
        var engine = new QcEngine(Options);
        var findings = engine.Evaluate(
            Ruleset(new QcRuleDefinition("QC-001", RuleSeverity.Warning, 0.3m, Enabled: false)),
            [Measurement(ext: 4000m)]);

        Assert.Empty(findings);
    }
}
