using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using MiniNpx.App.ViewModels;

namespace MiniNpx.App.Services;

/// <summary>Maps ViewModel types to their Views by naming convention.</summary>
public class ViewLocator : IDataTemplate
{
    public Control Build(object? data)
    {
        if (data is null)
        {
            return new TextBlock { Text = "Nothing to show." };
        }

        var name = data.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        return type is null
            ? new TextBlock { Text = $"View not found: {name}" }
            : (Control)Activator.CreateInstance(type)!;
    }

    public bool Match(object? data) => data is ViewModelBase;
}
