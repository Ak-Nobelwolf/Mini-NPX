using MiniNpx.Domain.Entities;

namespace MiniNpx.Application.Interfaces;

public interface INormalizationService
{
    void Normalize(IEnumerable<Measurement> measurements);
}
