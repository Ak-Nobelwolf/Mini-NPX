namespace MiniNpx.Application.DTOs;

/// <summary>
/// One raw CSV row, parsed but unvalidated. Numeric fields stay as strings
/// so that non-numeric input becomes a validation issue instead of a parse crash.
/// </summary>
public class AssayRowDto
{
    public int RowNumber { get; init; }

    public string RunId { get; init; } = default!;
    public string SampleId { get; init; } = default!;
    public string SampleType { get; init; } = default!;
    public string ProteinId { get; init; } = default!;
    public string ProteinName { get; init; } = default!;
    public string RawValue { get; init; } = default!;
    public string ExtensionControl { get; init; } = default!;
    public string PlateControl { get; init; } = default!;
}
