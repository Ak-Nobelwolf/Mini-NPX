namespace MiniNpx.Domain.Entities;

public class Assay
{
    public Guid AssayId { get; set; } = Guid.CreateVersion7();

    public string ProteinId { get; set; } = default!;
    public string ProteinName { get; set; } = default!;
}
