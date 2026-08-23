using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MiniNpx.App.Views;

/// <summary>Small Yes/No confirmation dialog, styled like the app's error dialog.</summary>
public static class Confirm
{
    public static Task<bool> ShowAsync(Window owner, string title, string message)
    {
        var tcs = new TaskCompletionSource<bool>();

        var yes = new Button { Content = "Delete", MinWidth = 80 };
        var no = new Button { Content = "Cancel", MinWidth = 80 };
        var panel = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 12,
            MaxWidth = 420,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { no, yes }
                }
            }
        };

        var dialog = new Window
        {
            Title = title,
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Icon = owner.Icon
        };
        void Finish(bool result)
        {
            tcs.TrySetResult(result);
            dialog.Close();
        }
        yes.Click += (_, _) => Finish(true);
        no.Click += (_, _) => Finish(false);
        dialog.Content = panel;
        _ = dialog.ShowDialog(owner);
        return tcs.Task;
    }
}
