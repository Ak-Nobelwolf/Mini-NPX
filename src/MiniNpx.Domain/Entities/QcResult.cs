using MiniNpx.Domain.Enums;

namespace MiniNpx.Domain.Entities;

public class QcResult
{
    public Guid QcResultId { get; set; } = Guid.CreateVersion7();

    public Guid RunId { get; set; }
    public Guid? MeasurementId { get; set; }
    public Guid RuleId { get; set; }
    public QcStatus Status { get; set; }
    public decimal? ObservedValue { get; set; }
    public string Message { get; set; } = default!;

    // Navigation properties
    public Measurement? Measurement { get; set; }
    public QcRule? Rule { get; set; }
}
