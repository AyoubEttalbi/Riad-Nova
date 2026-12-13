using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RiadNova.Application.DTOs;
using RiadNova.Application.Interfaces;

namespace RiadNova.Infrastructure.Services;

public class PdfService(IQrCodeService qrCodeService) : IPdfService
{
    public byte[] GenerateReservationVoucher(ReservationDto reservation)
    {
        var qrContent = $"RIADNOVA|{reservation.Reference}|{reservation.CheckIn:yyyy-MM-dd}|{reservation.CheckOut:yyyy-MM-dd}|{reservation.TotalPrice:0.00}";
        var qrImage = qrCodeService.GeneratePng(qrContent);
        var logo = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Assets", "pdf-logo.png"));

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(11).FontColor(Colors.Grey.Darken3));

                page.Header().Column(column =>
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(46).Height(46).Image(logo);
                        row.RelativeItem().PaddingLeft(10).Column(info =>
                        {
                            info.Item().Text("RIAD NOVA").FontSize(22).Bold().FontColor(Colors.Orange.Darken2);
                            info.Item().Text("Reservation Voucher").FontSize(12).SemiBold();
                        });
                    });
                    column.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Orange.Darken2);
                });

                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(12);

                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Column(info =>
                        {
                            info.Item().Text($"Reference: {reservation.Reference}").Bold();
                            info.Item().Text($"Status: {reservation.Status}");
                            info.Item().Text($"Created: {reservation.CreatedAt:yyyy-MM-dd HH:mm} UTC");
                        });
                        row.ConstantItem(130).AlignRight().Width(110).Image(qrImage);
                    });

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        void Row(string label, string value)
                        {
                            table.Cell().Background(Colors.Grey.Lighten4).Padding(6).Text(label).SemiBold();
                            table.Cell().Padding(6).Text(value);
                        }

                        Row("Customer", reservation.CustomerName);
                        Row("Check-in", reservation.CheckIn.ToString("yyyy-MM-dd"));
                        Row("Check-out", reservation.CheckOut.ToString("yyyy-MM-dd"));
                        Row("Nights", (reservation.CheckOut.DayNumber - reservation.CheckIn.DayNumber).ToString());
                        Row("Rooms", string.Join(", ", reservation.Rooms.Select(room => room.RoomNumber)));
                        Row("Payment", reservation.Payment is null ? "Not paid" : $"{reservation.Payment.Status} ({reservation.Payment.Method})");
                        Row("Total", $"{reservation.TotalPrice:0.00} MAD");
                    });

                    if (!string.IsNullOrWhiteSpace(reservation.Notes))
                        column.Item().Text($"Notes: {reservation.Notes}").Italic();

                    column.Item().Text("Scan the QR code at the reception to verify this reservation.")
                        .FontSize(9).FontColor(Colors.Grey.Medium);
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Riad Nova - ");
                    text.Span(DateTime.UtcNow.ToString("yyyy-MM-dd")).FontColor(Colors.Grey.Medium);
                });
            });
        });

        return document.GeneratePdf();
    }
}
