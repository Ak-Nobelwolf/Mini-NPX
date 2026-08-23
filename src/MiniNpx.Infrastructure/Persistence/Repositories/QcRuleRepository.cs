using Microsoft.EntityFrameworkCore;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Enums;

namespace MiniNpx.Infrastructure.Persistence.Repositories;

public class QcRuleRepository(AppDbContext db) : IQcRuleRepository
{
    public async Task<IReadOnlyDictionary<string, Guid>> EnsureRulesAsync(
        QcRuleset ruleset, CancellationToken ct = default)
    {
        var codes = ruleset.Rules.Select(r => r.Code).ToList();

        var existing = await db.QcRules
            .Where(r => r.Version == ruleset.Version && codes.Contains(r.RuleCode))
            .ToDictionaryAsync(r => r.RuleCode, r => r, ct);

        var map = new Dictionary<string, Guid>();

        foreach (var def in ruleset.Rules)
        {
            if (existing.TryGetValue(def.Code, out var entity))
            {
                map[def.Code] = entity.QcRuleId;
                continue;
            }

            var created = new QcRule
            {
                RuleCode = def.Code,
                Version = ruleset.Version,
                Severity = def.Severity,
                Threshold = def.Threshold,
                IsEnabled = def.Enabled
            };

            await db.QcRules.AddAsync(created, ct);
            map[def.Code] = created.QcRuleId;
        }

        await db.SaveChangesAsync(ct);

        return map;
    }
}
