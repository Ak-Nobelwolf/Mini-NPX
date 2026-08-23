using MiniNpx.Application.DTOs;

namespace MiniNpx.Application.DTOs;

public class ParsedImport
{
    public required string FileName { get; init; }
    public IReadOnlyList<AssayRowDto> Rows { get; init; } = [];
    public IReadOnlyList<ValidationIssue> StructuralIssues { get; init; } = [];

    public bool HasStructuralErrors =>
        StructuralIssues.Any(i => i.Severity == IssueSeverity.Error);
}
