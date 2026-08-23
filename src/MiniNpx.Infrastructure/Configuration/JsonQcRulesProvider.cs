using System.Text.Json;
using System.Text.Json.Serialization;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Infrastructure.Configuration;

/// <summary>
/// Loads the QC ruleset from a JSON file (default: data/config/qc-rules.json).
/// </summary>
public class JsonQcRulesProvider(string filePath) : IQcRulesProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<QcRuleset> GetCurrentAsync(CancellationToken ct = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"QC ruleset file not found: {filePath}. Expected next to the application data folder.", filePath);
        }

        await using var stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var ruleset = await JsonSerializer.DeserializeAsync<QcRuleset>(stream, JsonOptions, ct);

        return ruleset ?? throw new InvalidDataException($"QC ruleset file '{filePath}' is empty or invalid.");
    }
}
