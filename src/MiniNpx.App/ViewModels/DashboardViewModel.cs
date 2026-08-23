using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public record RunRowDto(Guid RunId, string Name, string SourceFile, string Status, DateTime ImportedAt);

public partial class DashboardViewModel : ViewModelBase
{
    private readonly IScreenFactory _screens;
    private readonly IRunRepository _runs;

    public DashboardViewModel(IScreenFactory screens, IRunRepository runs)
    {
        _screens = screens;
        _runs = runs;
        _ = LoadAsync();
    }

    public ObservableCollection<RunRowDto> RecentRuns { get; } = [];

    [ObservableProperty]
    private RunRowDto? _selectedRun;

    [ObservableProperty]
    private string _summaryText = "Loading…";

    [ObservableProperty]
    private string _errorText = "";

    public bool HasSelectedRun => SelectedRun is not null;

    public bool HasNoRuns => RecentRuns.Count == 0 && string.IsNullOrEmpty(ErrorText);

    partial void OnSelectedRunChanged(RunRowDto? value) =>
        OnPropertyChanged(nameof(HasSelectedRun));

    private async Task LoadAsync()
    {
        try
        {
            var recent = await _runs.GetRecentAsync(25);
            RecentRuns.Clear();
            foreach (var r in recent)
            {
                RecentRuns.Add(new RunRowDto(r.RunId, r.RunName, r.SourceFileName, r.Status.ToString(), r.ImportedAt));
            }
            OnPropertyChanged(nameof(HasNoRuns));

            var byStatus = recent.GroupBy(r => r.Status).Select(g => $"{g.Key}: {g.Count()}");
            SummaryText = recent.Count == 0
                ? "No runs imported yet. Click 'Start New Import' to begin."
                : string.Join("   |   ", byStatus);
        }
        catch (Exception ex)
        {
            ErrorText = $"Could not load runs: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StartImport() => Navigate(_screens.CreateImport());

    [RelayCommand]
    private void OpenQcReview()
    {
        if (SelectedRun is { } run)
        {
            Navigate(_screens.CreateQcReview(run.RunId));
        }
    }

    [RelayCommand]
    private void OpenResults()
    {
        if (SelectedRun is { } run)
        {
            Navigate(_screens.CreateResults(run.RunId));
        }
    }

    [RelayCommand]
    private void OpenExport()
    {
        if (SelectedRun is { } run)
        {
            Navigate(_screens.CreateExport(run.RunId));
        }
    }

    private void Navigate(ViewModelBase page) => _screens.NavigateTo(page);

    /// <summary>Called by the view after its confirm dialog resolves. Returns true when a row was deleted.</summary>
    public async Task<bool> DeleteRunAsync(Guid runId)
    {
        try
        {
            var deleted = await _runs.DeleteAsync(runId);
            await LoadAsync();
            return deleted;
        }
        catch (Exception ex)
        {
            ErrorText = $"Could not delete run: {ex.Message}";
            return false;
        }
    }
}
