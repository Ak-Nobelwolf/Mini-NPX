using System.Globalization;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;

namespace MiniNpx.Application.Services;

/// <summary>
/// Row-level validation of parsed import data. Pure and synchronous:
/// no file or database access. Numeric parsing uses the invariant culture.
/// </summary>
public class RunDataValidator : IFileValidator
{
    public IReadOnlyList<ValidationIssue> Validate(IReadOnlyList<AssayRowDto> rows)
    {
        var issues = new List<ValidationIssue>();

        foreach (var row in rows)
        {
            issues.AddRange(ValidateRequiredFields(row));
            issues.AddRange(ValidateNumericFields(row));
        }

        issues.AddRange(FindDuplicates(rows));

        return issues;
    }

    private static IEnumerable<ValidationIssue> ValidateRequiredFields(AssayRowDto row)
    {
        foreach (var (field, value) in Fields(row))
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                yield return new ValidationIssue(
                    IssueSeverity.Error,
                    "VAL-001",
                    row.RowNumber,
                    field,
                    $"Required field '{field}' is missing.");
            }
        }
    }

    private static IEnumerable<(string Field, string? Value)> Fields(AssayRowDto row)
    {
        yield return (nameof(AssayRowDto.RunId), row.RunId);
        yield return (nameof(AssayRowDto.SampleId), row.SampleId);
        yield return (nameof(AssayRowDto.SampleType), row.SampleType);
        yield return (nameof(AssayRowDto.ProteinId), row.ProteinId);
        yield return (nameof(AssayRowDto.ProteinName), row.ProteinName);
        yield return (nameof(AssayRowDto.RawValue), row.RawValue);
        yield return (nameof(AssayRowDto.ExtensionControl), row.ExtensionControl);
        yield return (nameof(AssayRowDto.PlateControl), row.PlateControl);
    }

    private static IEnumerable<ValidationIssue> ValidateNumericFields(AssayRowDto row)
    {
        foreach (var (field, value) in new[]
                 {
                     (nameof(AssayRowDto.RawValue), row.RawValue),
                     (nameof(AssayRowDto.ExtensionControl), row.ExtensionControl),
                     (nameof(AssayRowDto.PlateControl), row.PlateControl)
                 })
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue; // already reported by VAL-001
            }

            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                yield return new ValidationIssue(
                    IssueSeverity.Error,
                    "VAL-002",
                    row.RowNumber,
                    field,
                    $"Field '{field}' value '{value}' is not numeric.");
                continue;
            }

            // VAL-003 applies to control values only; RawValue may legitimately be any measurement.
            if (field != nameof(AssayRowDto.RawValue) && parsed <= 0)
            {
                yield return new ValidationIssue(
                    IssueSeverity.Error,
                    "VAL-003",
                    row.RowNumber,
                    field,
                    $"Field '{field}' must be greater than zero (got {parsed}).");
            }
        }
    }

    private static IEnumerable<ValidationIssue> FindDuplicates(IReadOnlyList<AssayRowDto> rows)
    {
        var duplicates = rows
            .Where(r => !string.IsNullOrWhiteSpace(r.SampleId) && !string.IsNullOrWhiteSpace(r.ProteinId))
            .GroupBy(r => (r.SampleId, r.ProteinId))
            .Where(g => g.Count() > 1);

        foreach (var group in duplicates)
        {
            var rowNumbers = string.Join(", ", group.Select(r => r.RowNumber));
            yield return new ValidationIssue(
                IssueSeverity.Error,
                "QC-005",
                group.Min(r => r.RowNumber),
                null,
                $"Duplicate sample+assay combination '{group.Key.SampleId}/{group.Key.ProteinId}' on rows: {rowNumbers}.");
        }
    }
}
