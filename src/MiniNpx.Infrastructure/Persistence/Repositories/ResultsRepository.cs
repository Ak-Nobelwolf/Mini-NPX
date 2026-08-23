using Microsoft.EntityFrameworkCore;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Infrastructure.Persistence.Repositories;

public class ResultsRepository(AppDbContext db) : IResultsRepository
{
    public async Task<RunSummaryDto?> GetRunSummaryAsync(Guid runId, CancellationToken ct = default)
    {
        var run = await db.ProcessingRuns.AsNoTracking()
            .FirstOrDefaultAsync(r => r.RunId == runId, ct);

        if (run is null)
        {
            return null;
        }

        var sampleCount = await db.Samples.CountAsync(s => s.RunId == runId, ct);
        var measurementCount = await db.Measurements.CountAsync(m => m.RunId == runId, ct);
        var proteinCount = await db.Measurements
            .Where(m => m.RunId == runId)
            .Select(m => m.AssayId)
            .Distinct()
            .CountAsync(ct);

        var qcCounts = await db.QcResults
            .Where(q => q.RunId == runId)
            .GroupBy(q => q.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        return new RunSummaryDto(
            run.RunId,
            run.RunName,
            run.SourceFileName,
            run.Status,
            run.ImportedAt,
            run.ProcessedAt,
            run.RulesetVersion,
            sampleCount,
            proteinCount,
            measurementCount,
            qcCounts.GetValueOrDefault(QcStatus.Pass),
            qcCounts.GetValueOrDefault(QcStatus.Warn),
            qcCounts.GetValueOrDefault(QcStatus.Fail));
    }

    public async Task<IReadOnlyList<ResultRowDto>> SearchMeasurementsAsync(
        ResultQuery query, CancellationToken ct = default)
    {
        var q =
            from m in db.Measurements.AsNoTracking()
            join s in db.Samples on m.SampleId equals s.SampleId
            join a in db.Assays on m.AssayId equals a.AssayId
            where m.RunId == query.RunId
            orderby s.SampleExternalId, a.ProteinId
            select new
            {
                m.MeasurementId,
                s.SampleExternalId,
                s.SampleType,
                a.ProteinId,
                a.ProteinName,
                m.RawValue,
                m.ExtensionControlValue,
                m.PlateControlValue,
                m.NormalizedValue,
                QcStatuses = db.QcResults
                    .Where(qr => qr.MeasurementId == m.MeasurementId)
                    .Select(qr => qr.Status)
                    .ToList()
            };

        if (!string.IsNullOrWhiteSpace(query.SampleText))
        {
            q = q.Where(x => x.SampleExternalId.Contains(query.SampleText));
        }

        if (!string.IsNullOrWhiteSpace(query.ProteinText))
        {
            q = q.Where(x => x.ProteinId.Contains(query.ProteinText));
        }

        if (query.Status is { } status)
        {
            q = q.Where(x => x.QcStatuses.Any(st => st == status));
        }

        // ponytail: worst-QC computed client-side over tiny per-row status lists;
        // swap for a SQL-side rank column if result sets grow large.
        var rows = await q.Skip(query.Skip).Take(query.EffectiveTake).ToListAsync(ct);

        return rows
            .Select(r => new ResultRowDto(
                r.MeasurementId,
                r.SampleExternalId,
                r.SampleType,
                r.ProteinId,
                r.ProteinName,
                r.RawValue,
                r.ExtensionControlValue,
                r.PlateControlValue,
                r.NormalizedValue,
                r.QcStatuses.Count == 0 ? null : r.QcStatuses.Max()))
            .ToList();
    }

    public async Task<IReadOnlyList<QcResultRowDto>> SearchQcResultsAsync(
        ResultQuery query, CancellationToken ct = default)
    {
        var q = db.QcResults.AsNoTracking()
            .Where(qr => qr.RunId == query.RunId);

        if (!string.IsNullOrWhiteSpace(query.SampleText))
        {
            q = q.Where(qr => qr.Measurement!.Sample!.SampleExternalId.Contains(query.SampleText));
        }

        if (!string.IsNullOrWhiteSpace(query.ProteinText))
        {
            q = q.Where(qr => qr.Measurement!.Assay!.ProteinId.Contains(query.ProteinText));
        }

        if (query.Status is { } status)
        {
            q = q.Where(qr => qr.Status == status);
        }

        var rows = await q
            .Take(query.EffectiveTake)
            .Select(qr => new QcResultRowDto(
                qr.QcResultId,
                qr.Rule!.RuleCode,
                qr.Rule.Severity,
                qr.Status,
                qr.Measurement != null ? qr.Measurement.Sample!.SampleExternalId : null,
                qr.Measurement != null ? qr.Measurement.Assay!.ProteinId : null,
                qr.ObservedValue,
                qr.Message))
            .ToListAsync(ct);

        return rows
            .OrderByDescending(r => r.Status)
            .ThenBy(r => r.RuleCode)
            .ThenBy(r => r.SampleExternalId)
            .ToList();
    }
}
