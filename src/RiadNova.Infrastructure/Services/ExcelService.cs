using System.Globalization;
using System.Reflection;
using ClosedXML.Excel;
using RiadNova.Application.Interfaces;

namespace RiadNova.Infrastructure.Services;

public class ExcelService : IExcelService
{
    public byte[] Export<T>(IEnumerable<T> rows, string sheetName)
    {
        var items = rows.ToList();
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanRead)
            .ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(sheetName) ? "Export" : sheetName);

        for (var column = 0; column < properties.Count; column++)
        {
            var cell = sheet.Cell(1, column + 1);
            cell.Value = properties[column].Name;
            cell.Style.Font.Bold = true;
        }

        for (var row = 0; row < items.Count; row++)
        {
            for (var column = 0; column < properties.Count; column++)
            {
                var value = properties[column].GetValue(items[row]);
                SetValue(sheet.Cell(row + 2, column + 1), value);
            }
        }

        sheet.Columns().AdjustToContents();
        sheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public IReadOnlyList<T> Import<T>(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var usedRange = sheet.RangeUsed();
        if (usedRange is null)
            return [];

        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite)
            .ToDictionary(property => property.Name, StringComparer.OrdinalIgnoreCase);
        var hasDefaultConstructor = typeof(T).GetConstructor(Type.EmptyTypes) is not null;
        var constructor = hasDefaultConstructor
            ? null
            : typeof(T).GetConstructors().OrderByDescending(ctor => ctor.GetParameters().Length).First();

        var headerRow = usedRange.FirstRow();
        var headers = headerRow.Cells().Select(cell => cell.GetString().Trim()).ToList();
        var results = new List<T>();

        for (var rowNumber = 2; rowNumber <= usedRange.RowCount(); rowNumber++)
        {
            var row = sheet.Row(rowNumber);
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var column = 0; column < headers.Count; column++)
            {
                var text = row.Cell(column + 1).GetString();
                if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrEmpty(headers[column]))
                    values[headers[column]] = text;
            }

            if (values.Count == 0)
                continue;

            if (constructor is not null)
            {
                var arguments = constructor.GetParameters()
                    .Select(parameter => values.TryGetValue(parameter.Name!, out var text)
                        ? ConvertValue(text, parameter.ParameterType)
                        : DefaultValue(parameter))
                    .ToArray();
                results.Add((T)constructor.Invoke(arguments));
                continue;
            }

            var item = Activator.CreateInstance<T>();
            foreach (var (header, text) in values)
            {
                if (properties.TryGetValue(header, out var property))
                    property.SetValue(item, ConvertValue(text, property.PropertyType));
            }

            results.Add(item);
        }

        return results;
    }

    private static void SetValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                break;
            case string text:
                cell.Value = text;
                break;
            case bool flag:
                cell.Value = flag;
                break;
            case DateOnly date:
                cell.Value = date.ToDateTime(TimeOnly.MinValue);
                cell.Style.DateFormat.Format = "yyyy-mm-dd";
                break;
            case DateTime dateTime:
                cell.Value = dateTime;
                break;
            case decimal or double or float or int or long or short:
                cell.Value = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                break;
            default:
                if (value.GetType().IsEnum)
                    cell.Value = value.ToString();
                else
                    cell.Value = value.ToString();
                break;
        }
    }

    private static object? DefaultValue(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
            return parameter.DefaultValue;
        if (parameter.ParameterType == typeof(string))
            return string.Empty;
        return parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null;
    }

    private static object ConvertValue(string text, Type type)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        if (target == typeof(string))
            return text;
        if (target == typeof(DateOnly))
            return DateOnly.Parse(text, CultureInfo.InvariantCulture);
        if (target == typeof(Guid))
            return Guid.Parse(text);
        if (target.IsEnum)
            return Enum.Parse(target, text, ignoreCase: true);

        return Convert.ChangeType(text, target, CultureInfo.InvariantCulture);
    }
}
