using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AirlineReservation.Infrastructure.Services;

public class QuestPdfBoardingPassGenerator : IBoardingPassGenerator
{
    static QuestPdfBoardingPassGenerator()
    {
        // Community license declaration as required by QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
        QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
    }

    public Task<byte[]> GenerateBoardingPassPdfAsync(BoardingPassModel model, CancellationToken cancellationToken = default)
    {
        // 1. Generate QR Code bytes using QRCoder (PngByteQRCode is completely platform-independent)
        byte[] qrCodeBytes;
        using (var qrGenerator = new QRCodeGenerator())
        {
            using var qrCodeData = qrGenerator.CreateQrCode(model.QrCodePayload, QRCodeGenerator.ECCLevel.M);
            using var qrCode = new PngByteQRCode(qrCodeData);
            qrCodeBytes = qrCode.GetGraphic(10);
        }

        var (depLocalTime, depTzLabel) = TimeZoneHelper.ConvertUtcToAirportLocal(
            model.DepartureTimeUtc,
            model.DepartureTimeZone);
        var (boardingLocalTime, _) = TimeZoneHelper.ConvertUtcToAirportLocal(
            model.BoardingTimeUtc,
            model.DepartureTimeZone);

        // 2. Build PDF Document
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5.Landscape());
                page.Margin(20, Unit.Point);
                page.PageColor(Colors.Grey.Lighten4);
                page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(9).FontColor("#0F172A"));

                page.Content().Column(col =>
                {
                    col.Item().Background(Colors.White).Border(1).BorderColor("#CBD5E1").CornerRadius(10).Row(row =>
                    {
                        // ================= LEFT: MAIN PASS (70%) =================
                        row.RelativeItem(7).Padding(16).Column(main =>
                        {
                            // Top Bar: Brand & PNR
                            main.Item().Row(top =>
                            {
                                top.RelativeItem().Column(brand =>
                                {
                                    brand.Item().Text(model.AirlineName.ToUpperInvariant())
                                        .FontSize(13).Bold().FontColor("#0A2540");
                                    brand.Item().Text("ELEKTRON MİNİK TALONU / BOARDING PASS")
                                        .FontSize(8).FontColor("#64748B").LetterSpacing(0.05f);
                                });

                                top.AutoItem().Background("#EBF3FF").PaddingHorizontal(10).PaddingVertical(4).CornerRadius(6).Row(pnrBox =>
                                {
                                    pnrBox.AutoItem().Text("PNR: ").FontSize(8).Bold().FontColor("#0052CC");
                                    pnrBox.AutoItem().Text(model.PnrCode).FontSize(11).Bold().FontColor("#0052CC");
                                });
                            });

                            main.Item().PaddingVertical(8).LineHorizontal(1).LineColor("#E2E8F0");

                            // Passenger & Route Banner
                            main.Item().Row(paxRow =>
                            {
                                paxRow.RelativeItem(5).Column(pax =>
                                {
                                    pax.Item().Text("SƏRNİŞİN / PASSENGER").FontSize(7).FontColor("#64748B");
                                    pax.Item().Text(model.PassengerName.ToUpperInvariant()).FontSize(11).Bold().FontColor("#0A2540");
                                    pax.Item().Text($"PASPORT: {model.PassportNumber}").FontSize(8).FontColor("#64748B");
                                });

                                paxRow.RelativeItem(7).Column(route =>
                                {
                                    route.Item().Row(r =>
                                    {
                                        r.RelativeItem().Column(dep =>
                                        {
                                            dep.Item().Text(model.DepartureAirportCode).FontSize(18).Bold().FontColor("#0052CC");
                                            dep.Item().Text(model.DepartureCity).FontSize(8).FontColor("#64748B");
                                        });

                                        r.AutoItem().PaddingHorizontal(8).PaddingTop(4).Text("➔").FontSize(14).FontColor("#94A3B8");

                                        r.RelativeItem().Column(arr =>
                                        {
                                            arr.Item().Text(model.ArrivalAirportCode).FontSize(18).Bold().FontColor("#0052CC");
                                            arr.Item().Text(model.ArrivalCity).FontSize(8).FontColor("#64748B");
                                        });
                                    });
                                });
                            });

                            main.Item().PaddingVertical(8).LineHorizontal(1).LineColor("#E2E8F0");

                            // Flight Details Grid (4 items)
                            main.Item().Row(grid =>
                            {
                                grid.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("REYS / FLIGHT").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.FlightNumber).FontSize(10).Bold();
                                    c.Item().Text(model.AircraftModel).FontSize(7).FontColor("#94A3B8");
                                });

                                grid.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("TARİX / DATE").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(depLocalTime.ToString("dd.MM.yyyy")).FontSize(10).Bold();
                                    c.Item().Text(depTzLabel).FontSize(7).FontColor("#94A3B8");
                                });

                                grid.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("UÇUŞ / DEP TIME").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(depLocalTime.ToString("HH:mm")).FontSize(12).Bold().FontColor("#0A2540");
                                });

                                grid.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("MİNİK / BOARDING").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(boardingLocalTime.ToString("HH:mm")).FontSize(12).Bold().FontColor("#0052CC");
                                });
                            });

                            main.Item().PaddingVertical(8).LineHorizontal(1).LineColor("#E2E8F0");

                            // Seat, Gate, Terminal & Ticket Number
                            main.Item().Row(bottom =>
                            {
                                bottom.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("QAPI / GATE").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.Gate).FontSize(11).Bold();
                                });

                                bottom.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("TERMINAL").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.Terminal).FontSize(11).Bold();
                                });

                                bottom.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("YER / SEAT").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.SeatNumber).FontSize(14).Bold().FontColor("#0052CC");
                                });

                                bottom.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("SİNİF / CLASS").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.SeatClass.ToUpperInvariant()).FontSize(10).Bold();
                                });

                                bottom.RelativeItem(2).Column(c =>
                                {
                                    c.Item().Text("BİLET / TICKET NO").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.TicketNumber).FontSize(8).FontFamily("Lato");
                                });
                            });

                            // Ancillary services (Baggage & Meal)
                            main.Item().PaddingTop(6).Row(anc =>
                            {
                                anc.RelativeItem().Text($"BAQAJ / BAGGAGE: {AncillaryPricing.GetBaggageDisplayName(model.BaggageOption)}")
                                    .FontSize(7.5f).FontColor("#334155");
                                anc.RelativeItem().Text($"YEMƏK / MEAL: {AncillaryPricing.GetMealDisplayName(model.MealOption)}")
                                    .FontSize(7.5f).FontColor("#334155");
                            });

                            // Bottom warning notice
                            main.Item().PaddingTop(8).Text("Qeyd: Qapı uçuşa 15 dəqiqə qalmış bağlanır. Zəhmət olmasa vaxtında minik qapısına yaxınlaşın.")
                                .FontSize(7).Italic().FontColor("#94A3B8");
                        });

                        // ================= PERFORATION LINE =================
                        row.AutoItem().LineVertical(1).LineColor("#CBD5E1");

                        // ================= RIGHT: TEAR-OFF STUB (30%) =================
                        row.RelativeItem(3).Background("#F8FAFC").Padding(12).Column(stub =>
                        {
                            stub.Item().Text("MİNİK TALONU").FontSize(9).Bold().FontColor("#0A2540");
                            stub.Item().Text("PASSENGER STUB").FontSize(7).FontColor("#64748B");

                            stub.Item().PaddingTop(4).Text(model.PassengerName.ToUpperInvariant())
                                .FontSize(9).Bold().FontColor("#0A2540");

                            stub.Item().PaddingTop(6).Row(sr =>
                            {
                                sr.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("REYS").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.FlightNumber).FontSize(9).Bold();
                                });
                                sr.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("YER").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(model.SeatNumber).FontSize(11).Bold().FontColor("#0052CC");
                                });
                            });

                            stub.Item().PaddingTop(4).Row(sr2 =>
                            {
                                sr2.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("MARŞRUT").FontSize(7).FontColor("#64748B");
                                    c.Item().Text($"{model.DepartureAirportCode}➔{model.ArrivalAirportCode}").FontSize(8).Bold();
                                });
                                sr2.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("TARİX").FontSize(7).FontColor("#64748B");
                                    c.Item().Text(depLocalTime.ToString("dd.MM")).FontSize(8).Bold();
                                });
                            });

                            // QR Code
                            stub.Item().PaddingTop(10).AlignCenter().Width(85).Height(85).Image(qrCodeBytes);

                            stub.Item().PaddingTop(4).AlignCenter().Text($"PNR: {model.PnrCode}")
                                .FontSize(8).Bold().FontColor("#0052CC");
                        });
                    });
                });
            });
        });

        var pdfBytes = document.GeneratePdf();
        return Task.FromResult(pdfBytes);
    }
}
