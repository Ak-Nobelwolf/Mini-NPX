namespace MiniNpx.Domain.Entities;

public class Measurement
{
    public Guid MeasurementId { get; set; } = Guid.CreateVersion7();

    public Guid RunId { get; set; }
    public Guid SampleId { get; set; }
    public Guid AssayId { get; set; }

    public decimal RawValue { get; set; }
    public decimal ExtensionControlValue { get; set; }
    public decimal PlateControlValue { get; set; }
    public decimal? NormalizedValue { get; set; }

    // Navigation properties
    public Sample? Sample { get; set; }
    public Assay? Assay { get; set; }
}
