using RiadNova.Application.DTOs;
using RiadNova.Infrastructure.Services;

namespace RiadNova.UnitTests;

public class ImportExportTests
{
    private static readonly CustomerDto[] Customers =
    [
        new(Guid.NewGuid(), "Sara", "Alami", "sara@example.com", "+212600000001", DateTime.UtcNow, 2),
        new(Guid.NewGuid(), "Omar", "Benali", "omar@example.com", "+212600000002", DateTime.UtcNow, 0)
    ];

    [Fact]
    public void Excel_export_of_customers_can_be_imported_as_save_requests()
    {
        var service = new ExcelService();

        var bytes = service.Export(Customers, "Customers");
        using var stream = new MemoryStream(bytes);
        var rows = service.Import<SaveCustomerRequest>(stream);

        Assert.Equal(2, rows.Count);
        Assert.Equal(new SaveCustomerRequest("Sara", "Alami", "sara@example.com", "+212600000001"), rows[0]);
        Assert.Equal("Benali", rows[1].LastName);
    }

    [Fact]
    public void Csv_export_of_customers_can_be_imported_as_save_requests()
    {
        var service = new CsvService();

        var bytes = service.Export(Customers);
        using var stream = new MemoryStream(bytes);
        var rows = service.Import<SaveCustomerRequest>(stream);

        Assert.Equal(2, rows.Count);
        Assert.Equal("omar@example.com", rows[1].Email);
    }
}
