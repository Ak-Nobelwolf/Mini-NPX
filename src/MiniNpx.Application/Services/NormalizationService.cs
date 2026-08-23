using MiniNpx.Application.Interfaces;
using MiniNpx.Domain.Entities;
using MiniNpx.Domain.Rules;

namespace MiniNpx.Application.Services;

/// <summary>
/// Thin application wrapper over the pure domain calculator so the processing
/// pipeline can depend on an interface (DI-friendly, mockable).
/// </summary>
public class NormalizationService(NormalizationOptions options) : INormalizationService
{
    public static readonly NormalizationOptions Defaults = new();

    public void Normalize(IEnumerable<Measurement> measurements)
    {
        foreach (var m in measurements)
        {
            EducationalNormalizer.ApplyTo(m, options);
        }
    }
}
