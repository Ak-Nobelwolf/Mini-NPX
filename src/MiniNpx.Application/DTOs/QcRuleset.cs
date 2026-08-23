using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.DTOs;

/// <summary>
/// One configurable QC rule as loaded from configuration (not yet persisted).
/// </summary>
public record QcRuleDefinition(
    string Code,
    RuleSeverity Severity,
    decimal? Threshold = null,
    bool Enabled = true);

/// <summary>
/// A versioned bundle of QC rules. The version is stamped onto every processed run.
/// </summary>
public record QcRuleset(string Version, IReadOnlyList<QcRuleDefinition> Rules);
