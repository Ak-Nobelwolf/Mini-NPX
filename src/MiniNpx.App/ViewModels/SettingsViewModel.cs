using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using System.Collections.ObjectModel;
using System.Reflection;
using MiniNpx.Application.DTOs;
using MiniNpx.Application.Interfaces;
using MiniNpx.App.Services;

namespace MiniNpx.App.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel(IQcRulesProvider rulesProvider)
    {
        AppVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "dev";
        DatabaseStatus = "Checking…";
        _ = LoadAsync(rulesProvider);
    }

    [ObservableProperty]
    private string _appVersion;

    [ObservableProperty]
    private string _databaseStatus;

    [ObservableProperty]
    private string _rulesetVersion = "-";

    public ObservableCollection<string> Rules { get; } = [];

    private async Task LoadAsync(IQcRulesProvider rulesProvider)
    {
        try
        {
            var ruleset = await rulesProvider.GetCurrentAsync();
            RulesetVersion = ruleset.Version;
            Rules.Clear();
            foreach (var rule in ruleset.Rules)
            {
                Rules.Add($"{rule.Code}  |  {rule.Severity}  |  threshold: {(rule.Threshold?.ToString() ?? "n/a")}  |  {(rule.Enabled ? "enabled" : "disabled")}");
            }

            var dbOk = await AppServices.CanReachDatabaseAsync();
            DatabaseStatus = dbOk
                ? $"Connected ({AppServices.ConnectionString})"
                : "NOT connected - check SQL Server and Windows Authentication.";
        }
        catch (Exception ex)
        {
            DatabaseStatus = $"Error: {ex.Message}";
        }
    }
}
