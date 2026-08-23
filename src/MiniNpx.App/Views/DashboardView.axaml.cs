using Avalonia.Controls;
using Avalonia.Interactivity;
using MiniNpx.App.ViewModels;

namespace MiniNpx.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        DeleteButton.Click += OnDeleteClicked;
    }

    private async void OnDeleteClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DashboardViewModel vm || vm.SelectedRun is not { } run)
        {
            return;
        }
        if (TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }
        var name = string.IsNullOrWhiteSpace(run.Name) ? run.RunId.ToString() : run.Name;
        if (await Confirm.ShowAsync(owner, "Delete run", $"Delete run '{name}' and all its data? This cannot be undone."))
        {
            await vm.DeleteRunAsync(run.RunId);
        }
    }
}
