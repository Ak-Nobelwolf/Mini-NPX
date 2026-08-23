using MiniNpx.Application.DTOs;
using MiniNpx.Domain.Entities;

namespace MiniNpx.Application.Interfaces;

public interface IRunRepository
{
    Task AddAsync(ProcessingRun run, CancellationToken ct = default);
    Task<ProcessingRun?> GetByIdAsync(Guid runId, CancellationToken ct = default);

    /// <summary>Returns a change-tracked run including its measurements (for processing).</summary>
    Task<ProcessingRun?> GetForProcessingAsync(Guid runId, CancellationToken ct = default);
    Task<IReadOnlyList<ProcessingRun>> GetRecentAsync(int count = 20, CancellationToken ct = default);
    /// <summary>Deletes a run and all its child rows in one transaction. Returns false if not found.</summary>
    Task<bool> DeleteAsync(Guid runId, CancellationToken ct = default);
    Task AddQcResultsAsync(Guid runId, IEnumerable<QcResult> results, CancellationToken ct = default);
    Task AddEventsAsync(IEnumerable<ProcessingEvent> events, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}

public interface IQcRuleRepository
{
    /// <summary>Upserts rule definitions and returns code -> QcRuleId.</summary>
    Task<IReadOnlyDictionary<string, Guid>> EnsureRulesAsync(DTOs.QcRuleset ruleset, CancellationToken ct = default);
}

public interface IAssayRepository
{
    /// <summary>Upserts assays by ProteinId and returns ProteinId -> AssayId.</summary>
    Task<IReadOnlyDictionary<string, Guid>> EnsureAssaysAsync(
        IReadOnlyCollection<(string ProteinId, string ProteinName)> proteins, CancellationToken ct = default);
}

public interface IResultsRepository
{
    Task<RunSummaryDto?> GetRunSummaryAsync(Guid runId, CancellationToken ct = default);
    Task<IReadOnlyList<ResultRowDto>> SearchMeasurementsAsync(ResultQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<QcResultRowDto>> SearchQcResultsAsync(ResultQuery query, CancellationToken ct = default);
}
