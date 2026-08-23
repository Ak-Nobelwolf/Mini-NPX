namespace MiniNpx.Application.DTOs;

/// <summary>
/// A single validation finding for one row/field of an imported file.
/// Codes follow the specification: VAL-001..003 are errors, QC-005 is the
/// duplicate-measurement error.
/// </summary>
public record ValidationIssue(
    IssueSeverity Severity,
    string Code,
    int? RowNumber,
    string? Field,
    string Message);
