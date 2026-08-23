using MiniNpx.Application.DTOs;
using MiniNpx.Domain.Enums;
using MiniNpx.Infrastructure.Configuration;

namespace MiniNpx.Infrastructure.Tests;

public class JsonQcRulesProviderTests
{
    private static string DataPath(params string[] parts) =>
        Path.Combine([AppContext.BaseDirectory, "data", ..parts]);

    [Fact]
    public async Task DefaultRuleset_ParsesAllFourRules()
    {
        var provider = new JsonQcRulesProvider(DataPath("config", "qc-rules.json"));

        var ruleset = await provider.GetCurrentAsync();

        Assert.Equal("v1", ruleset.Version);
        Assert.Equal(4, ruleset.Rules.Count);
        Assert.All(ruleset.Rules, r => Assert.Equal(RuleSeverity.Warning, r.Severity));
        Assert.Contains(ruleset.Rules, r => r.Code == "QC-001" && r.Threshold == 0.3m);
        Assert.Contains(ruleset.Rules, r => r.Code == "QC-003" && r.Threshold == 3.0m);
        Assert.All(ruleset.Rules, r => Assert.True(r.Enabled));
    }

    [Fact]
    public async Task MissingFile_ThrowsFileNotFoundException()
    {
        var provider = new JsonQcRulesProvider(DataPath("nope.json"));

        await Assert.ThrowsAsync<FileNotFoundException>(() => provider.GetCurrentAsync());
    }
}
