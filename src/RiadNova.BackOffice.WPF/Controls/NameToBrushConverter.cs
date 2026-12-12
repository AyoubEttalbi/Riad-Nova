using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RiadNova.BackOffice.WPF.Controls;

public class NameToBrushConverter : IValueConverter
{
    private static readonly Brush[] Palette =
    [
        Freeze("#2D5BFF"), Freeze("#38A8E8"), Freeze("#14B8A6"),
        Freeze("#F59E0B"), Freeze("#F43F5E"), Freeze("#8B5CF6")
    ];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value?.ToString() ?? string.Empty;
        var hash = 17;
        foreach (var c in text)
            hash = unchecked(hash * 31 + c);
        return Palette[(hash & 0x7FFFFFFF) % Palette.Length];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static Brush Freeze(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
