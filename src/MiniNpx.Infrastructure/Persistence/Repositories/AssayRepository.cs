using Microsoft.EntityFrameworkCore;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;

namespace MiniNpx.Infrastructure.Persistence.Repositories;

public class AssayRepository(AppDbContext db) : IAssayRepository
{
    public async Task<IReadOnlyDictionary<string, Guid>> EnsureAssaysAsync(
        IReadOnlyCollection<(string ProteinId, string ProteinName)> proteins, CancellationToken ct = default)
    {
        var ids = proteins.Select(p => p.ProteinId).ToList();

        var existing = await db.Assays
            .Where(a => ids.Contains(a.ProteinId))
            .ToDictionaryAsync(a => a.ProteinId, a => a.AssayId, ct);

        var map = new Dictionary<string, Guid>(existing);

        foreach (var (proteinId, proteinName) in proteins)
        {
            if (map.ContainsKey(proteinId))
            {
                continue;
            }

            var created = new Assay { ProteinId = proteinId, ProteinName = proteinName };
            await db.Assays.AddAsync(created, ct);
            map[proteinId] = created.AssayId;
        }

        await db.SaveChangesAsync(ct);

        return map;
    }
}
