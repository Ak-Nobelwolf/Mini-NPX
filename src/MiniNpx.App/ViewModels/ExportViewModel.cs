using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class ExportViewModel : ViewModelBase
{
    private readonly IExportService _export;
    private readonly IPickFileService _picker;
    private readonly IResultsRepository _results;

    public ExportViewModel(
        IExportService export, IPickFileService picker, IResultsRepository results, Guid runId)
    {
        _export = export;
        _picker = picker;
        _results = results;
        RunId = runId;
        _ = LoadRunNameAsync();
    }

    public Guid RunId { get; }

    [ObservableProperty]
    private string _runName = "";

    [ObservableProperty]
    private string _folderPath = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _resultText = "";

    public ObservableCollection<string> WrittenFiles { get; } = [];

    private async Task LoadRunNameAsync()
    {
        var summary = await _results.GetRunSummaryAsync(RunId);
        RunName = summary?.RunName ?? RunId.ToString();
    }

    [RelayCommand]
    private async Task PickFolderAsync()
    {
        var folder = await _picker.PickFolderAsync();
        if (folder is not null)
        {
            FolderPath = folder;
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (string.IsNullOrWhiteSpace(FolderPath))
        {
            ResultText = "Choose an output folder first.";
            return;
        }

        IsBusy = true;
        ResultText = "";
        try
        {
            var result = await _export.ExportAsync(new ExportRequest(RunId, FolderPath));
            WrittenFiles.Clear();
            foreach (var file in result.WrittenFiles)
            {
                WrittenFiles.Add(file);
            }

            ResultText = $"Exported {result.MeasurementRows} measurement row(s) and {result.QcRows} QC row(s).";
        }
        catch (Exception ex)
        {
            ResultText = $"Export failed: {ex.Message}. Processed results are kept - you can retry with another path.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
