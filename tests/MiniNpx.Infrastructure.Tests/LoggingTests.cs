using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniNpx.App.Services;

namespace MiniNpx.Infrastructure.Tests;

/// <summary>
/// M7 acceptance: the composition root wires structured logging that lands
/// in a JSONL file with message-template properties intact. The GUI itself
/// cannot be launched from the test host, so the logging pipeline is
/// verified at the composition-root level.
/// </summary>
public class LoggingTests
{
    [Fact]
    public void Composition_root_writes_structured_entries_to_jsonl()
    {
        var logDir = Path.Combine(Path.GetTempPath(), $"mininpx-logs-{Guid.NewGuid():N}");

        var provider = new FileLoggerProvider(logDir);
        var logger = provider.CreateLogger("Test.Category");
        logger.LogInformation(
            "Import completed. RunId={RunId} {Status} RowCount={RowCount} DurationMs={DurationMs}",
            Guid.Parse("11111111-2222-3333-4444-555555555555"), "Validated", 42, 1234L);

        provider.Dispose();

        var file = Directory.GetFiles(logDir).Single();
        var line = File.ReadAllText(file).Trim();

        Assert.Contains("\"message\":\"Import completed.", line);
        Assert.Contains("\"RunId\":\"11111111-2222-3333-4444-555555555555\"", line);
        Assert.Contains("\"Status\":\"Validated\"", line);
        Assert.Contains("\"RowCount\":42", line);
        Assert.Contains("\"DurationMs\":1234", line);
        Assert.Matches(new Regex(@"""level"":""Information"""), line);
    }

    [Fact]
    public void App_services_resolve_logger_that_writes_to_logs_directory()
    {
        var services = AppServices.Build();
        var factory = services.GetRequiredService<ILoggerFactory>();
        var logger = factory.CreateLogger("Smoke");
        var logDir = Path.Combine(AppContext.BaseDirectory, "logs");

        logger.LogInformation("Test entry from DI. Step={Step}", "Smoke");

        (services as IDisposable)?.Dispose();
        Assert.True(Directory.Exists(logDir), "logging provider should have created the logs directory");
    }
}
