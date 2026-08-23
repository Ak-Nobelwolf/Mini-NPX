using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace MiniNpx.App.Services;

public interface IPickFileService
{
    Task<string?> PickCsvAsync();
    Task<string?> PickFolderAsync();
}

public class PickFileService : IPickFileService
{
    private Window? _owner;

    public void Attach(Window owner) => _owner = owner;

    public async Task<string?> PickCsvAsync()
    {
        if (_owner is null)
        {
            return null;
        }

        var files = await _owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select assay run CSV",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("CSV files") { Patterns = ["*.csv"] }
            ]
        });

        return files.Count > 0 ? files[0].Path.LocalPath : null;
    }

    public async Task<string?> PickFolderAsync()
    {
        if (_owner is null)
        {
            return null;
        }

        var folders = await _owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select export folder",
            AllowMultiple = false
        });

        return folders.Count > 0 ? folders[0].Path.LocalPath : null;
    }
}
