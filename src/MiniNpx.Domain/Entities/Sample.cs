namespace MiniNpx.Domain.Entities;

public class Sample
{
    public Guid SampleId { get; set; } = Guid.CreateVersion7();

    public Guid RunId { get; set; }
    public string SampleExternalId { get; set; } = default!;
    public string SampleType { get; set; } = default!;

    // Navigation properties
    public ProcessingRun? Run { get; set; }
}
