using Microsoft.EntityFrameworkCore;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;

namespace MiniNpx.Infrastructure.Persistence.Repositories;

public class RunRepository(AppDbContext db) : IRunRepository
{
    public async Task AddAsync(ProcessingRun run, CancellationToken ct = default)
    {
        db.ProcessingRuns.Add(run);
        await db.SaveChangesAsync(ct);
    }

    public Task<ProcessingRun?> GetByIdAsync(Guid runId, CancellationToken ct = default) =>
        db.ProcessingRuns.AsNoTracking()
            .FirstOrDefaultAsync(r => r.RunId == runId, ct);

    public Task<ProcessingRun?> GetForProcessingAsync(Guid runId, CancellationToken ct = default) =>
        db.ProcessingRuns
            .Include(r => r.Measurements)
            .FirstOrDefaultAsync(r => r.RunId == runId, ct);

    public async Task AddQcResultsAsync(Guid runId, IEnumerable<QcResult> results, CancellationToken ct = default)
    {
        foreach (var result in results)
        {
            await db.QcResults.AddAsync(result, ct);
        }
    }

    public async Task AddEventsAsync(IEnumerable<ProcessingEvent> events, CancellationToken ct = default)
    {
        foreach (var e in events)
        {
            await db.ProcessingEvents.AddAsync(e, ct);
        }
    }

    public async Task<IReadOnlyList<ProcessingRun>> GetRecentAsync(int count = 20, CancellationToken ct = default) =>
        await db.ProcessingRuns.AsNoTracking()
            .OrderByDescending(r => r.ImportedAt)
            .Take(count)
            .ToListAsync(ct);

    // ponytail: explicit ordered deletes — DB cascades exist but cross-table paths are NoAction,
    // so deleting children first avoids any cascade-path ambiguity. Swap to pure cascade if schema evolves.
    public async Task<bool> DeleteAsync(Guid runId, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.QcResults.Where(q => q.RunId == runId).ExecuteDeleteAsync(ct);
        await db.ProcessingEvents.Where(e => e.RunId == runId).ExecuteDeleteAsync(ct);
        await db.Measurements.Where(m => m.RunId == runId).ExecuteDeleteAsync(ct);
        await db.Samples.Where(s => s.RunId == runId).ExecuteDeleteAsync(ct);
        var deleted = await db.ProcessingRuns.Where(r => r.RunId == runId).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
        return deleted > 0;
    }

    public async Task SaveAsync(CancellationToken ct = default) =>
        await db.SaveChangesAsync(ct);
}
