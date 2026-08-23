using MiniNpx.Domain.Enums;

namespace MiniNpx.Domain.Entities;

public class ProcessingEvent
{
    public Guid EventId { get; set; } = Guid.CreateVersion7();

    public Guid RunId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public ProcessingStep Step { get; set; }
    public string Status { get; set; } = default!;
    public string Message { get; set; } = default!;
}
