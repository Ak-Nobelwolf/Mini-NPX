using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.Interfaces;
using MiniNpx.Application.UseCases;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class ProcessingViewModel : ViewModelBase
{
    private readonly ProcessRunUseCase _processUseCase;
    private readonly IScreenFactory _screens;

    public ProcessingViewModel(ProcessRunUseCase processUseCase, Guid runId, IScreenFactory screens)
    {
        _processUseCase = processUseCase;
        RunId = runId;
        _screens = screens;
        _ = RunAsync();
    }

    public Guid RunId { get; }

    [ObservableProperty]
    private bool _isBusy = true;

    [ObservableProperty]
    private string _statusText = "Normalizing measurements…";

    public ObservableCollection<string> StepLog { get; } = [];

    private async Task RunAsync()
    {
        try
        {
            StepLog.Add($"Starting processing for run {RunId}.");

            StatusText = "Applying educational normalization…";
            var outcome = await Task.Run(() => _processUseCase.ExecuteAsync(RunId));

            StepLog.Add($"Normalized and evaluated: {outcome.MeasurementsProcessed} measurement(s).");
            StepLog.Add($"QC findings: {outcome.WarnCount} warning(s), {outcome.FailCount} failure(s).");
            StepLog.Add($"Final status: {outcome.FinalStatus}.");

            StatusText = $"Done. {outcome.WarnCount} warning(s), {outcome.FailCount} failure(s).";
            IsBusy = false;

            await Task.Delay(600);
            _screens.NavigateTo(_screens.CreateSummary(RunId));
        }
        catch (Exception ex)
        {
            StatusText = $"Processing failed: {ex.Message}";
            StepLog.Add(StatusText);
            IsBusy = false;
        }
    }
}
