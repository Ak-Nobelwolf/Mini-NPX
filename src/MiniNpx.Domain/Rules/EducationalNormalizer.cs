namespace MiniNpx.Domain.Rules;

using MiniNpx.Domain.Entities;

/// <summary>
/// Tuning knobs for normalization and control-based QC checks.
/// Defaults chosen so the bundled sample dataset produces values in a
/// readable log2 range.
/// </summary>
public record NormalizationOptions(
    decimal ReferenceExtensionControl = 1000m,
    decimal ReferencePlateControl = 1000m,
    double Epsilon = 1e-9);

/// <summary>
/// EDUCATIONAL approximation of control-based normalization on a log2 scale.
/// This is NOT the proprietary Olink production algorithm; it exists to make
/// the pipeline deterministic, explainable and testable.
///
///   dCt            = RawValue / ExtensionControlValue
///   PlateFactor    = PlateControlValue / ReferencePlateControl
///   AdjustedRatio  = dCt / PlateFactor
///   EducationalNpx = log2(max(AdjustedRatio, Epsilon))
/// </summary>
public static class EducationalNormalizer
{
    public static decimal Compute(
        decimal rawValue,
        decimal extensionControl,
        decimal plateControl,
        NormalizationOptions options)
    {
        var dCt = (double)(rawValue / extensionControl);
        var plateFactor = (double)(plateControl / options.ReferencePlateControl);
        var adjustedRatio = dCt / plateFactor;

        return (decimal)Math.Log2(Math.Max(adjustedRatio, options.Epsilon));
    }

    public static decimal Compute(decimal rawValue, decimal extensionControl, decimal plateControl) =>
        Compute(rawValue, extensionControl, plateControl, new NormalizationOptions());

    public static void ApplyTo(Measurement measurement, NormalizationOptions options)
    {
        measurement.NormalizedValue = Compute(
            measurement.RawValue,
            measurement.ExtensionControlValue,
            measurement.PlateControlValue,
            options);
    }
}
