using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Application.UseCases;

namespace MiniNpx.App.Services;

public class ScreenFactory(
    IRunRepository runs,
    IResultsRepository results,
    IFileImporter importer,
    IFileValidator validator,
    ImportRunUseCase importUseCase,
    ProcessRunUseCase processUseCase,
    IExportService export,
    IQcRulesProvider rulesProvider,
    PickFileService picker) : IScreenFactory
{
    public ViewModels.DashboardViewModel CreateDashboard() =>
        new(this, runs);

    public ViewModels.ImportViewModel CreateImport() =>
        new(importer, validator, importUseCase, picker, this);

    public ViewModels.ValidationViewModel CreateValidation(ImportRunOutcome outcome) =>
        new(outcome, this);

    public ViewModels.ProcessingViewModel CreateProcessing(Guid runId) =>
        new(processUseCase, runId, this);

    public ViewModels.RunSummaryViewModel CreateSummary(Guid runId) =>
        new(results, runId, this);

    public ViewModels.QcReviewViewModel CreateQcReview(Guid runId) =>
        new(results, runId, this);

    public ViewModels.ResultsExplorerViewModel CreateResults(Guid runId) =>
        new(results, runId, this);

    public ViewModels.ExportViewModel CreateExport(Guid runId) =>
        new(export, picker, results, runId);

    public ViewModels.SettingsViewModel CreateSettings() =>
        new(rulesProvider);

    /// <summary>Set once by the shell so child screens can navigate. Implementation detail, not on the interface.</summary>
    internal Action<ViewModels.ViewModelBase>? Navigator { get; set; }

    public void NavigateTo(ViewModels.ViewModelBase page) => Navigator?.Invoke(page);
}
