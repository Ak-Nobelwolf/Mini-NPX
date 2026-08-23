using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MiniNpx.App.ViewModels;

namespace MiniNpx.App.Views;

public partial class ImportView : UserControl
{
    public ImportView()
    {
        InitializeComponent();
        AddHandler(DragDrop.DropEvent, OnDropped);
    }

    private async void OnDropped(object? sender, DragEventArgs e)
    {
        if (DataContext is not ImportViewModel vm)
        {
            return;
        }
        var file = e.DataTransfer?.Items.FirstOrDefault()?.TryGetFile();
        var path = file?.Path.LocalPath;
        if (path is null || !path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        await vm.SetFileAsync(path);
    }
}
