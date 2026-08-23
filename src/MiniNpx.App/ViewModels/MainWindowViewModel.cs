using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ScreenFactory _screens;

    public MainWindowViewModel(ScreenFactory screens)
    {
        _screens = screens;
        _screens.Navigator = NavigateTo;
        CurrentPage = _screens.CreateDashboard();
    }

    [ObservableProperty]
    private ViewModelBase _currentPage;

    public void NavigateTo(ViewModelBase page) => CurrentPage = page;

    [RelayCommand]
    private void ShowDashboard() => NavigateTo(_screens.CreateDashboard());

    [RelayCommand]
    private void ShowImport() => NavigateTo(_screens.CreateImport());

    [RelayCommand]
    private void ShowSettings() => NavigateTo(_screens.CreateSettings());
}
