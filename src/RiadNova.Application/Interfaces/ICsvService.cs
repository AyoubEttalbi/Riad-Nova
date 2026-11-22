namespace RiadNova.Application.Interfaces;

public interface ICsvService
{
    byte[] Export<T>(IEnumerable<T> rows);
    IReadOnlyList<T> Import<T>(Stream stream);
}
