using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniNpx.App.Views;

namespace MiniNpx.App;

public partial class App : Avalonia.Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = Services.AppServices.Build();
            var log = services.GetRequiredService<ILogger<App>>();

            var version = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "dev";
            log.LogInformation("Application started. Version={Version} Step={Step}", version, "Startup");

            desktop.ShutdownRequested += (_, _) =>
                log.LogInformation("Application stopped. {Step}={StepValue}", "Shutdown", "Completed");

            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                log.LogError(
                    e.Exception,
                    "Unhandled UI exception. RunId={RunId} Step={Step}",
                    Guid.Empty, "Unknown");
                e.Handled = true;

                if (desktop.MainWindow is { } owner)
                {
                    ShowErrorDialog(owner, e.Exception, log);
                }
            };

            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                log.LogCritical(
                    e.ExceptionObject as Exception,
                    "Unhandled non-UI exception. IsTerminating={IsTerminating}",
                    e.IsTerminating);

            desktop.MainWindow = new MainWindow
            {
                DataContext = new ViewModels.MainWindowViewModel(
                    services.GetRequiredService<Services.ScreenFactory>())
            };
            services.GetRequiredService<Services.PickFileService>()
                .Attach((Window)desktop.MainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Spec FR-11: unexpected exceptions surface a clear summary, never a raw crash.</summary>
    private static void ShowErrorDialog(Window owner, Exception ex, ILogger<App> log)
    {
        try
        {
            var message = new TextBox
            {
                Text = $"{ex.GetType().Name}: {ex.Message}",
                IsReadOnly = true,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Height = 90,
                MaxWidth = 540
            };

            var close = new Button { Content = "Close" };
            var panel = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Something went wrong. The application logged the details and remains usable.",
                        FontWeight = FontWeight.SemiBold,
                        TextWrapping = TextWrapping.Wrap,
                        MaxWidth = 540
                    },
                    message,
                    close
                }
            };

            var dialog = new Window
            {
                Title = "Unexpected error",
                SizeToContent = SizeToContent.WidthAndHeight,
                CanResize = false,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = panel
            };
            close.Click += (_, _) => dialog.Close();
            _ = dialog.ShowDialog(owner);
        }
        catch (Exception dialogEx)
        {
            log.LogError(dialogEx, "Failed to show error dialog. Step={Step}", "ErrorDialog");
        }
    }
}

