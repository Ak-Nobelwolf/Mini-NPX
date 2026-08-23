using MiniNpx.Application.DTOs;

namespace MiniNpx.Application.Interfaces;

public interface IFileImporter
{
    Task<ParsedImport> ParseAsync(string filePath, CancellationToken ct = default);
}
