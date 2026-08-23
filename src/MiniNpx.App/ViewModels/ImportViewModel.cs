using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.Application.UseCases;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class ImportViewModel : ViewModelBase
{
    private readonly IFileImporter _importer;
    private readonly IFileValidator _validator;
    private readonly ImportRunUseCase _importUseCase;
    private readonly IPickFileService _picker;
    private readonly IScreenFactory _screens;

    public ImportViewModel(
        IFileImporter importer,
        IFileValidator validator,
        ImportRunUseCase importUseCase,
        IPickFileService picker,
        IScreenFactory screens)
    {
        _importer = importer;
        _validator = validator;
        _importUseCase = importUseCase;
        _picker = picker;
        _screens = screens;
    }

    [ObservableProperty]
    private string _fileName = "";

    [ObservableProperty]
    private string _selectedPath = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hasPreview;

    [ObservableProperty]
    private string _previewNote = "Pick a CSV file to see a preview and validation summary.";

    public ObservableCollection<AssayRowDto> PreviewRows { get; } = [];

    [ObservableProperty]
    private string _validationSummary = "";

    [ObservableProperty]
    private bool _canImport;

    private IReadOnlyList<AssayRowDto> _allRows = [];

    private ParsedImport? _parsed;

    [RelayCommand]
    private async Task PickFileAsync()
    {
        var path = await _picker.PickCsvAsync();
        if (path is null)
        {
            return;
        }
        await SetFileAsync(path);
    }

    /// <summary>Loads a CSV by absolute path — shared by the file picker and drag &amp; drop.</summary>
    public async Task SetFileAsync(string path)
    {
        SelectedPath = path;
        FileName = Path.GetFileName(path);
        IsBusy = true;
        CanImport = false;
        PreviewRows.Clear();

        try
        {
            _parsed = await _importer.ParseAsync(path);

            if (_parsed.HasStructuralErrors)
            {
                ValidationSummary = $"File-level problems: {_parsed.StructuralIssues.Count}. Fix the file before importing.";
                PreviewNote = "The file could not be parsed into the expected format.";
                HasPreview = false;
                return;
            }

            _allRows = _parsed.Rows;

            foreach (var row in _allRows.Take(20))
            {
                PreviewRows.Add(row);
            }

            HasPreview = true;
            var issues = _validator.Validate(_allRows);
            var errors = issues.Count(i => i.Severity == IssueSeverity.Error);
            var warnings = issues.Count(i => i.Severity == IssueSeverity.Warning);

            PreviewNote = $"Showing first {PreviewRows.Count} of {_allRows.Count} rows.";
            ValidationSummary = errors == 0 && warnings == 0
                ? $"All {_allRows.Count} rows valid. Ready to import."
                : $"{errors} error(s), {warnings} warning(s) across {_allRows.Count} rows.";
            CanImport = errors == 0;
        }
        catch (Exception ex)
        {
            ValidationSummary = $"Import failed: {ex.Message}";
            PreviewNote = "";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        if (!CanImport || _parsed is null || _allRows.Count == 0)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var outcome = await _importUseCase.ExecuteAsync(SelectedPath);
            _screens.NavigateTo(_screens.CreateValidation(outcome));
        }
        finally
        {
            IsBusy = false;
        }
    }
}
