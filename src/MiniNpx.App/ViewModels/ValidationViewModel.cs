using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using Avalonia.Media;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.UseCases;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class ValidationViewModel : ViewModelBase
{
    private readonly IScreenFactory _screens;

    public ValidationViewModel(ImportRunOutcome outcome, IScreenFactory screens)
    {
        _screens = screens;
        Outcome = outcome;

        foreach (var issue in outcome.Issues)
        {
            Issues.Add(issue);
        }

        ContinueEnabled = outcome.Accepted;
        SummaryText = outcome.Accepted
            ? $"'{outcome.FileName}' accepted: {outcome.RowCount} rows, {outcome.WarningCount} warning(s), 0 errors."
            : $"'{outcome.FileName}' was NOT imported: {outcome.ErrorCount} error(s) must be fixed first.";
    }

    public ImportRunOutcome Outcome { get; }

    public ObservableCollection<ValidationIssue> Issues { get; } = [];

    [ObservableProperty]
    private bool _continueEnabled;

    [ObservableProperty]
    private string _summaryText = "";

    public IBrush SummaryBrush => Outcome.Accepted
        ? (Outcome.WarningCount > 0 ? Brushes.Orange : Brushes.ForestGreen)
        : Brushes.Crimson;

    [RelayCommand]
    private void ContinueProcessing()
    {
        if (ContinueEnabled && Outcome.RunId is { } runId)
        {
            _screens.NavigateTo(_screens.CreateProcessing(runId));
        }
    }

    [RelayCommand]
    private void BackToDashboard() => _screens.NavigateTo(_screens.CreateDashboard());
}
