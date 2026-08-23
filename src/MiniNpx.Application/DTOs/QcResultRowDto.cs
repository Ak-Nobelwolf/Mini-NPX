using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.DTOs;

public record QcResultRowDto(
    Guid QcResultId,
    string RuleCode,
    RuleSeverity Severity,
    QcStatus Status,
    string? SampleExternalId,
    string? ProteinId,
    decimal? ObservedValue,
    string Message);
