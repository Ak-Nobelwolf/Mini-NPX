using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.DTOs;

/// <summary>
/// One row of the Results Explorer: a measurement with sample/protein labels
/// and the QC statuses recorded against it.
/// </summary>
public record ResultRowDto(
    Guid MeasurementId,
    string SampleExternalId,
    string SampleType,
    string ProteinId,
    string ProteinName,
    decimal RawValue,
    decimal ExtensionControlValue,
    decimal PlateControlValue,
    decimal? NormalizedValue,
    QcStatus? WorstQcStatus);
