using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Application.Services;
using MiniNpx.Application.UseCases;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.Tests;

/// <summary>
/// In-memory fakes prove the processing orchestration without a database.
/// </summary>
public class ProcessRunUseCaseTests
{
    private class FakeRunRepository : IRunRepository
    {
        public ProcessingRun? Stored { get; set; }
        public List<QcResult> QcResults { get; } = [];
        public List<ProcessingEvent> Events { get; } = [];

        public Task AddAsync(ProcessingRun run, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<ProcessingRun?> GetByIdAsync(Guid runId, CancellationToken ct = default) =>
            Task.FromResult(Stored);

        public Task<ProcessingRun?> GetForProcessingAsync(Guid runId, CancellationToken ct = default) =>
            Task.FromResult(Stored?.RunId == runId ? Stored : null);

        public Task<IReadOnlyList<ProcessingRun>> GetRecentAsync(int count = 20, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<bool> DeleteAsync(Guid runId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task AddQcResultsAsync(Guid runId, IEnumerable<QcResult> results, CancellationToken ct = default)
        {
            QcResults.AddRange(results);
            return Task.CompletedTask;
        }

        public Task AddEventsAsync(IEnumerable<ProcessingEvent> events, CancellationToken ct = default)
        {
            Events.AddRange(events);
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeRuleRepository : IQcRuleRepository
    {
        public Dictionary<string, Guid> IdByCode { get; } = new();

        public Task<IReadOnlyDictionary<string, Guid>> EnsureRulesAsync(QcRuleset ruleset, CancellationToken ct = default)
        {
            foreach (var rule in ruleset.Rules)
            {
                if (!IdByCode.TryGetValue(rule.Code, out var id))
                {
                    id = Guid.NewGuid();
                    IdByCode[rule.Code] = id;
                }
            }

            return Task.FromResult<IReadOnlyDictionary<string, Guid>>(IdByCode);
        }
    }

    private class FakeRulesProvider(QcRuleset ruleset) : IQcRulesProvider
    {
        public Task<QcRuleset> GetCurrentAsync(CancellationToken ct = default) => Task.FromResult(ruleset);
    }

    private static ProcessingRun ValidatedRunWithMeasurements(int count = 2)
    {
        var run = new ProcessingRun
        {
            RunName = "T",
            SourceFileName = "t.csv",
            RulesetVersion = "v1",
            Status = RunStatus.Validated
        };

        for (var i = 0; i < count; i++)
        {
            run.Measurements.Add(new Measurement
            {
                RunId = run.RunId,
                SampleId = Guid.NewGuid(),
                AssayId = Guid.NewGuid(),
                RawValue = 1000m + i,
                ExtensionControlValue = 1000m,
                PlateControlValue = 1000m
            });
        }

        return run;
    }

    private static (ProcessRunUseCase Sut, FakeRunRepository Runs, FakeRuleRepository Rules) BuildSut(
        QcRuleset ruleset)
    {
        var runsRepo = new FakeRunRepository();
        var rulesRepo = new FakeRuleRepository();
        var sut = new ProcessRunUseCase(
            runsRepo,
            rulesRepo,
            new NormalizationService(NormalizationService.Defaults),
            new QcEngine(NormalizationService.Defaults),
            new FakeRulesProvider(ruleset));

        return (sut, runsRepo, rulesRepo);
    }

    private static readonly QcRuleset CleanRuleset =
        new("v1", [new QcRuleDefinition("QC-003", RuleSeverity.Warning, 3.0m)]);

    private static readonly QcRuleset WarningRuleset =
        new("v1",
        [
            new QcRuleDefinition("QC-001", RuleSeverity.Warning, 0.1m),
            new QcRuleDefinition("QC-003", RuleSeverity.Warning, 3.0m)
        ]);

    [Fact]
    public async Task AllMeasurementsPass_ShouldMarkRunProcessed()
    {
        var run = ValidatedRunWithMeasurements();
        var (sut, runs, rules) = BuildSut(CleanRuleset);
        runs.Stored = run;

        var outcome = await sut.ExecuteAsync(run.RunId);

        Assert.Equal(RunStatus.Processed, outcome.FinalStatus);
        Assert.Equal(2, outcome.MeasurementsProcessed);
        Assert.Equal(0, outcome.WarnCount);
        Assert.All(run.Measurements, m => Assert.NotNull(m.NormalizedValue));
        Assert.NotNull(run.ProcessedAt);
        Assert.Empty(runs.QcResults);
    }

    [Fact]
    public async Task DeviatingControls_ProduceWarnResults()
    {
        var run = ValidatedRunWithMeasurements();
        run.Measurements.First().ExtensionControlValue = 2000m; // log2(2) deviation -> QC-001 warn

        var (sut, runs, rules) = BuildSut(WarningRuleset);
        runs.Stored = run;

        var outcome = await sut.ExecuteAsync(run.RunId);

        Assert.Equal(1, outcome.WarnCount);
        var qcResult = Assert.Single(runs.QcResults);
        Assert.Equal(QcStatus.Warn, qcResult.Status);
        Assert.Equal(rules.IdByCode["QC-001"], qcResult.RuleId);
    }

    [Fact]
    public async Task BlockingValidationError_ShouldPreventProcessing()
    {
        // A run still in Imported state must never be processed.
        var run = ValidatedRunWithMeasurements();
        run.Status = RunStatus.Imported;
        var (sut, runs, _) = BuildSut(CleanRuleset);
        runs.Stored = run;

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ExecuteAsync(run.RunId));
        Assert.Equal(RunStatus.Imported, run.Status);
    }

    [Fact]
    public async Task UnknownRun_Throws()
    {
        var (sut, _, _) = BuildSut(CleanRuleset);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.ExecuteAsync(Guid.NewGuid()));
    }
}
