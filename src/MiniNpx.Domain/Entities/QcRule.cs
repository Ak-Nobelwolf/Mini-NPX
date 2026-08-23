using MiniNpx.Domain.Enums;

namespace MiniNpx.Domain.Entities;

public class QcRule
{
    public Guid QcRuleId { get; set; } = Guid.CreateVersion7();

    public string RuleCode { get; set; } = default!;
    public string Version { get; set; } = default!;
    public RuleSeverity Severity { get; set; }
    public decimal? Threshold { get; set; }
    public bool IsEnabled { get; set; } = true;
}
