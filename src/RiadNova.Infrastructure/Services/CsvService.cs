using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using RiadNova.Application.Interfaces;

namespace RiadNova.Infrastructure.Services;

public class CsvService : ICsvService
{
    public byte[] Export<T>(IEnumerable<T> rows)
    {
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, leaveOpen: true))
        using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
        {
            csv.WriteRecords(rows);
        }

        return stream.ToArray();
    }

    public IReadOnlyList<T> Import<T>(Stream stream)
    {
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null
        });

        return csv.GetRecords<T>().ToList();
    }
}
