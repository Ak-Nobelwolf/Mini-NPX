using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MiniNpx.Application.DTOs;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Infrastructure.Export;

/// <summary>
/// Exports processed run results as two CSV files (measurements + QC findings)
/// into the chosen folder. Educational MVP: plain CSV, UTF-8, no streaming.
/// </summary>
public class CsvExporter(Persistence.AppDbContext db, ILogger<CsvExporter>? logger = null) : IExportService
{
    private readonly ILogger<CsvExporter> _log = logger ?? NullLogger<CsvExporter>.Instance;

    public async Task<ExportResult> ExportAsync(ExportRequest request, CancellationToken ct = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _log.LogInformation("Export started. RunId={RunId} {Step}={StepValue}", request.RunId, "Export", "Started");

        try
        {
            return await ExportCoreAsync(request, stopwatch, ct);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Export failed. RunId={RunId} FolderPath={FolderPath} DurationMs={DurationMs}",
                request.RunId, request.FolderPath, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    private async Task<ExportResult> ExportCoreAsync(ExportRequest request, System.Diagnostics.Stopwatch stopwatch, CancellationToken ct)
    {
        var measurementRows = await (
            from m in db.Measurements.AsNoTracking()
            join s in db.Samples on m.SampleId equals s.SampleId
            join a in db.Assays on m.AssayId equals a.AssayId
            where m.RunId == request.RunId
            orderby s.SampleExternalId, a.ProteinId
            select new
            {
                s.SampleExternalId,
                s.SampleType,
                a.ProteinId,
                a.ProteinName,
                m.RawValue,
                m.ExtensionControlValue,
                m.PlateControlValue,
                m.NormalizedValue,
                WorstQc = db.QcResults
                    .Where(qr => qr.MeasurementId == m.MeasurementId)
                    .Select(qr => (QcStatus?)qr.Status)
                    .Max()
            }).ToListAsync(ct);

        var qcRows = await db.QcResults.AsNoTracking()
            .Where(qr => qr.RunId == request.RunId)
            .OrderByDescending(qr => qr.Status)
            .ThenBy(qr => qr.Rule!.RuleCode)
            .ThenBy(qr => qr.Measurement != null ? qr.Measurement.Sample!.SampleExternalId : null)
            .Select(qr => new
            {
                qr.Rule!.RuleCode,
                Severity = qr.Rule.Severity,
                Status = qr.Status,
                Sample = qr.Measurement != null ? qr.Measurement.Sample!.SampleExternalId : null,
                Protein = qr.Measurement != null ? qr.Measurement.Assay!.ProteinId : null,
                qr.ObservedValue,
                qr.Message
            }).ToListAsync(ct);

        Directory.CreateDirectory(request.FolderPath);

        var measurementsPath = Path.Combine(request.FolderPath, "measurements_export.csv");
        var sb = new StringBuilder();
        sb.AppendLine("SampleExternalId,SampleType,ProteinId,ProteinName,RawValue,ExtensionControlValue,PlateControlValue,NPX,WorstQcStatus");
        foreach (var r in measurementRows)
        {
            sb.AppendLine(string.Join(",",
                Esc(r.SampleExternalId),
                Esc(r.SampleType.ToString()),
                Esc(r.ProteinId),
                Esc(r.ProteinName),
                r.RawValue,
                r.ExtensionControlValue,
                r.PlateControlValue,
                r.NormalizedValue?.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) ?? "",
                r.WorstQc?.ToString() ?? ""));
        }
        await File.WriteAllTextAsync(measurementsPath, sb.ToString(), ct);

        var qcPath = Path.Combine(request.FolderPath, "qc_findings_export.csv");
        var qb = new StringBuilder();
        qb.AppendLine("RuleCode,RuleSeverity,QcStatus,SampleExternalId,ProteinId,ObservedValue,Message");
        foreach (var r in qcRows)
        {
            qb.AppendLine(string.Join(",",
                Esc(r.RuleCode),
                Esc(r.Severity.ToString()),
                Esc(r.Status.ToString()),
                Esc(r.Sample ?? ""),
                Esc(r.Protein ?? ""),
                r.ObservedValue?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                Esc(r.Message)));
        }
        await File.WriteAllTextAsync(qcPath, qb.ToString(), ct);

        stopwatch.Stop();
        _log.LogInformation(
            "Export completed. RunId={RunId} {Status} MeasurementRows={MeasurementRows} QcRows={QcRows} Files={Files} DurationMs={DurationMs}",
            request.RunId, "Completed", measurementRows.Count, qcRows.Count,
            $"{measurementsPath};{qcPath}", stopwatch.ElapsedMilliseconds);

        return new ExportResult(
            measurementRows.Count,
            qcRows.Count,
            [measurementsPath, qcPath]);
    }

    private static string Esc(string? value) =>
        value is null || !(value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            ? value ?? ""
            : $"\"{value.Replace("\"", "\"\"")}\"";
}
