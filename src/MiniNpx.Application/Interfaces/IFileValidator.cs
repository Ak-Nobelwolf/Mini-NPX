using MiniNpx.Application.DTOs;

namespace MiniNpx.Application.Interfaces;

public interface IFileValidator
{
    IReadOnlyList<ValidationIssue> Validate(IReadOnlyList<AssayRowDto> rows);
}
