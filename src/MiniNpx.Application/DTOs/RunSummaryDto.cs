using MiniNpx.Domain.Enums;

namespace MiniNpx.Application.DTOs;

public record RunSummaryDto(
    Guid RunId,
    string RunName,
    string SourceFileName,
    RunStatus Status,
    DateTime ImportedAt,
    DateTime? ProcessedAt,
    string RulesetVersion,
    int SampleCount,
    int ProteinCount,
    int MeasurementCount,
    int PassCount,
    int WarnCount,
    int FailCount);
