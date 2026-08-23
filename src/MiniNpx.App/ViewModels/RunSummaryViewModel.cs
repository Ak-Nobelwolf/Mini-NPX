using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class RunSummaryViewModel : ViewModelBase
{
    private readonly IScreenFactory _screens;

    public RunSummaryViewModel(IResultsRepository results, Guid runId, IScreenFactory screens)
    {
        _screens = screens;
        RunId = runId;
        _ = LoadAsync(results);
    }

    public Guid RunId { get; }

    [ObservableProperty]
    private string _runName = "";

    [ObservableProperty]
    private string _sourceFile = "";

    [ObservableProperty]
    private string _status = "";

    [ObservableProperty]
    private string _rulesetVersion = "";

    [ObservableProperty]
    private int _sampleCount;

    [ObservableProperty]
    private int _proteinCount;

    [ObservableProperty]
    private int _measurementCount;

    [ObservableProperty]
    private int _passCount;

    [ObservableProperty]
    private int _warnCount;

    [ObservableProperty]
    private int _failCount;

    [ObservableProperty]
    private string _durationText = "";

    [ObservableProperty]
    private string _errorText = "";

    private async Task LoadAsync(IResultsRepository results)
    {
        try
        {
            var s = await results.GetRunSummaryAsync(RunId);
            if (s is null)
            {
                ErrorText = "Run not found.";
                return;
            }

            RunName = s.RunName;
            SourceFile = s.SourceFileName;
            Status = s.Status.ToString();
            RulesetVersion = s.RulesetVersion;
            SampleCount = s.SampleCount;
            ProteinCount = s.ProteinCount;
            MeasurementCount = s.MeasurementCount;
            PassCount = s.PassCount;
            WarnCount = s.WarnCount;
            FailCount = s.FailCount;
            DurationText = s.ProcessedAt is { } processed
                ? $"{(processed - s.ImportedAt).TotalSeconds:F1} s"
                : "-";
        }
        catch (Exception ex)
        {
            ErrorText = ex.Message;
        }
    }

    [RelayCommand]
    private void OpenQcReview() => _screens.NavigateTo(_screens.CreateQcReview(RunId));

    [RelayCommand]
    private void OpenResults() => _screens.NavigateTo(_screens.CreateResults(RunId));

    [RelayCommand]
    private void OpenExport() => _screens.NavigateTo(_screens.CreateExport(RunId));

    [RelayCommand]
    private void BackToDashboard() => _screens.NavigateTo(_screens.CreateDashboard());
}
