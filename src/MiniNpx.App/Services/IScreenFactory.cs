using MiniNpx.Application.DTOs;
using MiniNpx.Application.UseCases;

namespace MiniNpx.App.Services;

/// <summary>
/// Single place that knows how to construct each screen's ViewModel,
/// so screens can navigate without depending on each other's constructors.
/// </summary>
public interface IScreenFactory
{
    ViewModels.DashboardViewModel CreateDashboard();
    ViewModels.ImportViewModel CreateImport();
    ViewModels.ValidationViewModel CreateValidation(ImportRunOutcome outcome);
    ViewModels.ProcessingViewModel CreateProcessing(Guid runId);
    ViewModels.RunSummaryViewModel CreateSummary(Guid runId);
    ViewModels.QcReviewViewModel CreateQcReview(Guid runId);
    ViewModels.ResultsExplorerViewModel CreateResults(Guid runId);
    ViewModels.ExportViewModel CreateExport(Guid runId);
    ViewModels.SettingsViewModel CreateSettings();

    /// <summary>Implemented by the shell: swaps the current screen.</summary>
    void NavigateTo(ViewModels.ViewModelBase page);
}
