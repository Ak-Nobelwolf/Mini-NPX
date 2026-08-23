using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace MiniNpx.App.Converters;

/// <summary>Maps run/QC status strings to indicator colors on data grids.</summary>
public class StatusToBrushConverter : IValueConverter
{
    public static readonly StatusToBrushConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value?.ToString() switch
        {
            "Pass" or "Completed" or "Processed" => Brushes.SeaGreen,
            "Warn" => Brushes.DarkGoldenrod,
            "Fail" or "QcFailed" => Brushes.Firebrick,
            "Validated" => Brushes.RoyalBlue,
            _ => Brushes.Gray
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
