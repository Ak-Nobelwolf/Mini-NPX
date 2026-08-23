using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Application.Services;
using MiniNpx.Application.UseCases;
using MiniNpx.Domain.Rules;
using MiniNpx.Infrastructure.Configuration;
using MiniNpx.Infrastructure.Import;
using MiniNpx.Infrastructure.Persistence;
using MiniNpx.Infrastructure.Persistence.Repositories;

namespace MiniNpx.App.Services;

/// <summary>
/// Composition root. The app resolves everything from a single scope:
/// a single-user desktop MVP shares one DbContext lifetime for simplicity.
/// </summary>
public static class AppServices
{
    public const string ConnectionString = AppDbContextDesignFactory.DefaultConnectionString;

    public static IServiceProvider Build()
    {
        var services = new ServiceCollection();

        services.AddSingleton(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options);
        services.AddTransient<AppDbContext>();

        // Infrastructure adapters
        services.AddTransient<IFileImporter, CsvRunImporter>();
        services.AddTransient<IRunRepository, RunRepository>();
        services.AddTransient<IResultsRepository, ResultsRepository>();
        services.AddTransient<IQcRuleRepository, QcRuleRepository>();
        services.AddTransient<IAssayRepository, AssayRepository>();
        services.AddTransient<IExportService, Infrastructure.Export.CsvExporter>();
        services.AddTransient<IQcRulesProvider>(_ =>
            new JsonQcRulesProvider(
                Path.Combine(AppContext.BaseDirectory, "data", "config", "qc-rules.json")));

        // Application services (pure)
        services.AddSingleton(NormalizationService.Defaults);
        services.AddTransient<INormalizationService, NormalizationService>();
        services.AddTransient<IQcEngine, QcEngine>();
        services.AddTransient<IFileValidator, RunDataValidator>();

        // Use cases
        services.AddTransient<ImportRunUseCase>();
        services.AddTransient<ProcessRunUseCase>();

        // UI shell: one picker instance (owns the attached window) and one factory
        // (holds the navigation callback), both shared for the app lifetime.
        services.AddSingleton<PickFileService>();
        services.AddSingleton<ScreenFactory>();
        services.AddSingleton<IScreenFactory>(sp => sp.GetRequiredService<ScreenFactory>());

        // Structured logging -> logs/mininpx-YYYYMMDD.log.jsonl next to the exe.
        services.AddLogging(b =>
        {
            b.SetMinimumLevel(LogLevel.Information);
            b.AddProvider(new FileLoggerProvider(
                Path.Combine(AppContext.BaseDirectory, "logs")));
        });

        return services.BuildServiceProvider();
    }

    public static async Task<bool> CanReachDatabaseAsync()
    {
        try
        {
            await using var conn = new SqlConnection(ConnectionString);
            await conn.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
