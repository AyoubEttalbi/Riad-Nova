namespace RiadNova.Application.Interfaces;

public interface IExcelService
{
    byte[] Export<T>(IEnumerable<T> rows, string sheetName);
    IReadOnlyList<T> Import<T>(Stream stream);
}
