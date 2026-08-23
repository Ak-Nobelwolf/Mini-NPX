using MiniNpx.Application.Interfaces;

namespace MiniNpx.Application.DTOs;

public record ExportRequest(Guid RunId, string FolderPath);

public record ExportResult(int MeasurementRows, int QcRows, IReadOnlyList<string> WrittenFiles);

public interface IExportService
{
    Task<ExportResult> ExportAsync(ExportRequest request, CancellationToken ct = default);
}
