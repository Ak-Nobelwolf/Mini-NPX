using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;
using MiniNpx.Domain.Enums;

namespace MiniNpx.App.ViewModels;

public partial class QcReviewViewModel : ViewModelBase
{
    private readonly IResultsRepository _results;
    private readonly IScreenFactory _screens;

    public QcReviewViewModel(IResultsRepository results, Guid runId, IScreenFactory screens)
    {
        _results = results;
        RunId = runId;
        _screens = screens;
        StatusOptions = ["Any", nameof(QcStatus.Pass), nameof(QcStatus.Warn), nameof(QcStatus.Fail)];
        SelectedStatus = StatusOptions[0];
        _ = SearchAsync();
    }

    public Guid RunId { get; }

    public IReadOnlyList<string> StatusOptions { get; }

    [ObservableProperty]
    private string _selectedStatus;

    [ObservableProperty]
    private string _sampleText = "";

    [ObservableProperty]
    private string _proteinText = "";

    public ObservableCollection<QcResultRowDto> Rows { get; } = [];

    [ObservableProperty]
    private QcResultRowDto? _selectedRow;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _truncationNote = "";

    [RelayCommand]
    private async Task SearchAsync()
    {
        IsBusy = true;
        TruncationNote = "";
        try
        {
            var query = new ResultQuery(
                RunId,
                SampleText: NullIfEmpty(SampleText),
                ProteinText: NullIfEmpty(ProteinText),
                Status: SelectedStatus is "Pass" ? QcStatus.Pass
                    : SelectedStatus is "Warn" ? QcStatus.Warn
                    : SelectedStatus is "Fail" ? QcStatus.Fail
                    : null);

            var rows = await _results.SearchQcResultsAsync(query);
            Rows.Clear();
            foreach (var row in rows)
            {
                Rows.Add(row);
            }

            if (rows.Count >= query.EffectiveTake)
            {
                TruncationNote = $"Showing first {rows.Count} findings - refine filters to narrow the list.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void BackToDashboard() => _screens.NavigateTo(_screens.CreateDashboard());

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
