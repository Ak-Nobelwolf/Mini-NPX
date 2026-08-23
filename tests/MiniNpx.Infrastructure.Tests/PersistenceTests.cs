using Microsoft.EntityFrameworkCore;
using MiniNpx.Application.DTOs;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;
using MiniNpx.Infrastructure.Persistence;
using MiniNpx.Infrastructure.Persistence.Repositories;

namespace MiniNpx.Infrastructure.Tests;

/// <summary>
/// Integration tests against a dedicated local SQL Server test database
/// (MiniNpx_Test). Recreated per test run.
/// </summary>
[Collection("SqlServer")]
public class PersistenceTests : IDisposable
{
    private const string TestConnectionString =
        @"Server=localhost;Database=MiniNpx_Test;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly AppDbContext _db;

    public PersistenceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureDeleted();
        _db.Database.EnsureCreated();
    }

    public void Dispose() => _db.Database.EnsureDeleted();

    [Fact]
    public async Task RunGraph_Roundtrips_WithMeasurementsAndQcResults()
    {
        var run = BuildRun();
        await _db.ProcessingRuns.AddAsync(run);
        await _db.SaveChangesAsync();

        // Simulate processing: set a normalized value and add a QC result.
        var measurement = run.Measurements.First();
        measurement.NormalizedValue = 0.123456m;
        var rule = new QcRule { RuleCode = "QC-001", Version = "v1", Severity = RuleSeverity.Warning, Threshold = 0.5m };
        await _db.QcRules.AddAsync(rule);
        // New child entity: must be added via DbSet so EF marks it Added
        // (nav-collection discovery would treat the pre-set GUID key as existing).
        await _db.QcResults.AddAsync(new QcResult
        {
            RunId = run.RunId,
            MeasurementId = measurement.MeasurementId,
            RuleId = rule.QcRuleId,
            Status = QcStatus.Warn,
            ObservedValue = 1.2m,
            Message = "Extension control deviation"
        });
        await _db.SaveChangesAsync();

        _db.ChangeTracker.Clear();

        var repo = new ResultsRepository(_db);
        var summary = await repo.GetRunSummaryAsync(run.RunId);

        Assert.NotNull(summary);
        Assert.Equal(2, summary!.SampleCount);
        Assert.Equal(2, summary.ProteinCount);
        Assert.Equal(4, summary.MeasurementCount);
        Assert.Equal(1, summary.WarnCount);

        // Two samples carry P001; narrowing by sample too must yield exactly one row.
        var rows = await repo.SearchMeasurementsAsync(
            new ResultQuery(run.RunId, SampleText: "S001", ProteinText: "P001"));
        var row = Assert.Single(rows);
        Assert.Equal(0.123456m, row.NormalizedValue);
        Assert.Equal(QcStatus.Warn, row.WorstQcStatus);

        var qcRows = await repo.SearchQcResultsAsync(new ResultQuery(run.RunId));
        var qcRow = Assert.Single(qcRows);
        Assert.Equal("QC-001", qcRow.RuleCode);
        Assert.Equal("S001", qcRow.SampleExternalId);
    }

    [Fact]
    public async Task DeleteAsync_RemovesRunAndAllChildRows()
    {
        var run = BuildRun();
        await _db.ProcessingRuns.AddAsync(run);
        await _db.SaveChangesAsync();
        var rule = new QcRule { RuleCode = "QC-001", Version = "v1", Severity = RuleSeverity.Warning, Threshold = 0.5m };
        await _db.QcRules.AddAsync(rule);
        await _db.QcResults.AddAsync(new QcResult
        {
            RunId = run.RunId,
            MeasurementId = run.Measurements.First().MeasurementId,
            RuleId = rule.QcRuleId,
            Status = QcStatus.Warn,
            ObservedValue = 1.2m,
            Message = "test"
        });
        await _db.SaveChangesAsync();

        var repo = new RunRepository(_db);

        Assert.True(await repo.DeleteAsync(run.RunId));
        Assert.False(await repo.DeleteAsync(run.RunId), "Second delete of the same run must report not-found.");

        _db.ChangeTracker.Clear();
        Assert.Equal(0, await _db.Samples.CountAsync(s => s.RunId == run.RunId));
        Assert.Equal(0, await _db.Measurements.CountAsync(m => m.RunId == run.RunId));
        Assert.Equal(0, await _db.QcResults.CountAsync(q => q.RunId == run.RunId));
        Assert.Equal(0, await _db.ProcessingRuns.CountAsync(r => r.RunId == run.RunId));
    }

    [Fact]
    public async Task UniqueConstraint_RejectsDuplicateSampleExternalIdPerRun()
    {
        var run = new ProcessingRun
        {
            RunName = "Uniqueness Run",
            SourceFileName = "uniqueness.csv",
            RulesetVersion = "v-test-1"
        };

        await _db.ProcessingRuns.AddAsync(run);
        await _db.SaveChangesAsync();

        await _db.Samples.AddAsync(new Sample { RunId = run.RunId, SampleExternalId = "S001", SampleType = "SAMPLE" });
        await _db.SaveChangesAsync();

        _db.Samples.Add(new Sample { RunId = run.RunId, SampleExternalId = "S001", SampleType = "SAMPLE" });

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    private static ProcessingRun BuildRun()
    {
        var run = new ProcessingRun
        {
            RunName = "Integration Run",
            SourceFileName = "integration.csv",
            RulesetVersion = "v-test-1"
        };

        var assayA = new Assay { ProteinId = "P001", ProteinName = "IL6" };
        var assayB = new Assay { ProteinId = "P002", ProteinName = "TNF" };

        foreach (var sampleId in new[] { "S001", "S002" })
        {
            var sample = new Sample { RunId = run.RunId, SampleExternalId = sampleId, SampleType = "SAMPLE" };
            run.Samples.Add(sample);

            foreach (var assay in new[] { assayA, assayB })
            {
                run.Measurements.Add(new Measurement
                {
                    RunId = run.RunId,
                    SampleId = sample.SampleId,
                    AssayId = assay.AssayId,
                    RawValue = 1000m,
                    ExtensionControlValue = 1000m,
                    PlateControlValue = 1000m
                });
            }
        }

        // Assays are global reference rows; EF discovers them via navigation.
        run.Measurements.First(m => m.AssayId == assayA.AssayId).Assay = assayA;
        run.Measurements.First(m => m.AssayId == assayB.AssayId).Assay = assayB;

        return run;
    }
}

[CollectionDefinition("SqlServer", DisableParallelization = true)]
public class SqlServerCollection;
