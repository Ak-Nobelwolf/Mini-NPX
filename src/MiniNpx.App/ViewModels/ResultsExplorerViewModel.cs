using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;
using MiniNpx.Domain.Enums;

namespace MiniNpx.App.ViewModels;

public partial class ResultsExplorerViewModel : ViewModelBase
{
    private readonly IResultsRepository _results;
    private readonly IScreenFactory _screens;

    public ResultsExplorerViewModel(IResultsRepository results, Guid runId, IScreenFactory screens)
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

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _truncationNote = "";

    public ObservableCollection<ResultRowDto> Rows { get; } = [];

    [ObservableProperty]
    private ResultRowDto? _selectedRow;

    public string DetailText => SelectedRow is not { } row ? "" :
        $"Sample {row.SampleExternalId} ({row.SampleType})  |  Protein {row.ProteinId} - {row.ProteinName}\n" +
        $"Raw: {row.RawValue}   Extension control: {row.ExtensionControlValue}   Plate control: {row.PlateControlValue}\n" +
        $"Educational NPX (log2 scale): {(row.NormalizedValue is { } npx ? npx.ToString("F4") : "not processed")}\n" +
        $"Worst QC state: {row.WorstQcStatus?.ToString() ?? "none"}";

    partial void OnSelectedRowChanged(ResultRowDto? value) => OnPropertyChanged(nameof(DetailText));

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
                Status: ParseStatus(SelectedStatus));

            var rows = await _results.SearchMeasurementsAsync(query);
            Rows.Clear();
            foreach (var row in rows)
            {
                Rows.Add(row);
            }

            if (rows.Count >= query.EffectiveTake)
            {
                // ponytail: no total count query - the note nudges filtering instead.
                TruncationNote = $"Showing first {rows.Count} rows - refine filters to narrow the list.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void BackToDashboard() => _screens.NavigateTo(_screens.CreateDashboard());

    private static QcStatus? ParseStatus(string s) => s switch
    {
        "Pass" => QcStatus.Pass,
        "Warn" => QcStatus.Warn,
        "Fail" => QcStatus.Fail,
        _ => null
    };

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
