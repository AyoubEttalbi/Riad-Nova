using System.Globalization;
using System.Windows.Data;

namespace RiadNova.BackOffice.WPF.Controls;

public class InitialsConverter : IValueConverter, IMultiValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Initials((value?.ToString() ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
        => Initials(values.Select(v => v?.ToString() ?? string.Empty).Where(v => v.Length > 0));

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static string Initials(IEnumerable<string> parts)
    {
        var letters = parts.Take(2).Select(p => char.ToUpperInvariant(p[0])).ToArray();
        return letters.Length == 0 ? "?" : new string(letters);
    }
}
