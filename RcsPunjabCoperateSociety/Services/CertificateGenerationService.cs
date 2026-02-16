using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Society;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class CertificateGenerationService : ICertificateGenerationService
    {
        public byte[] GenerateCertificate(ApplicationRegistration application, SocietyMaster society)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .Text("Government of Punjab")
                        .SemiBold().FontSize(24).FontColor(Colors.Blue.Medium).AlignCenter();

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(x =>
                        {
                            x.Spacing(20);

                            x.Item().Text("Certificate of Registration").Bold().FontSize(20).AlignCenter();
                            x.Item().Text($"Registration Number: {society.RegistrationNumber}").FontSize(14).AlignCenter();
                            
                            x.Item().Text(text =>
                            {
                                text.Span("This is to certify that ");
                                text.Span(society.SocietyName).Bold();
                                text.Span(" located at ");
                                text.Span($"{society.RegisteredAddress}, District {application.SocietyContactDetails?.DistrictName}").Bold();
                                text.Span(" has been registered under The Punjab Self-Supporting Cooperative Societies Act, 2006.");
                            });

                            x.Item().Text($"Date of Registration: {society.RegistrationDate:MMMM dd, yyyy}");
                            
                            x.Item().PaddingTop(30).Text("Registrar Cooperative Societies, Punjab").AlignRight();
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                        });
                });
            });

            return document.GeneratePdf();
        }
    }
}
