using MiniNpx.Domain.Rules;

namespace MiniNpx.Application.Tests;

public class NormalizationTests
{
    private const int Decimals = 6;

    [Fact]
    public void KnownInput_ProducesExpectedNpx()
    {
        // Raw=1200, Ext=1000 -> dCt = 1.2; Plate=1050/1000 -> factor 1.05
        // adjusted = 1.2 / 1.05 = 1.142857...; npx = log2(1.142857) ~= 0.192645
        var npx = EducationalNormalizer.Compute(1200m, 1000m, 1050m);

        Assert.Equal(0.192645m, Math.Round(npx, Decimals));
    }

    [Fact]
    public void BalancedControls_GiveNpxOfLog2RawOverExt()
    {
        // Plate == reference (1000) cancels out: npx = log2(Raw/Ext)
        var npx = EducationalNormalizer.Compute(2000m, 1000m, 1000m);

        Assert.Equal(1m, Math.Round(npx, Decimals)); // log2(2) = 1
    }

    [Fact]
    public void SameInputs_ProduceIdenticalOutputs()
    {
        var a = EducationalNormalizer.Compute(950m, 1000m, 980m);
        var b = EducationalNormalizer.Compute(950m, 1000m, 980m);

        Assert.Equal(a, b);
    }

    [Fact]
    public void ZeroRatio_IsClampedByEpsilon()
    {
        var npx = EducationalNormalizer.Compute(0m, 1000m, 1000m);

        var expected = (decimal)Math.Log2(1e-9);
        Assert.Equal(Math.Round(expected, Decimals), Math.Round(npx, Decimals));
    }

    [Theory]
    [InlineData(800d)]
    [InlineData(1200d)]
    public void HigherRawValue_NeverLowersNpx(double raw)
    {
        var lower = EducationalNormalizer.Compute((decimal)(raw - 10), 1000m, 1000m);
        var higher = EducationalNormalizer.Compute((decimal)raw, 1000m, 1000m);

        Assert.True(higher >= lower);
    }
}
