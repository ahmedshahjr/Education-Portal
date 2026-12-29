using System.Text;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoicePdf;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Documents;
using EducationPortal.Infrastructure.Documents.FeeInvoices;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The country layouts of the fee invoice PDF and the ZATCA QR payload (EDP-41).</summary>
public class FeeInvoiceRendererTests
{
    [TestCase(FeeInvoiceLayout.TermInvoice, "en")]
    [TestCase(FeeInvoiceLayout.UaeTaxInvoice, "ar")]
    [TestCase(FeeInvoiceLayout.SaudiSimplifiedTaxInvoice, "en")]
    [TestCase(FeeInvoiceLayout.PakistanBankChallan, "ur")]
    public void ShouldWriteOnePagePerInvoiceInEveryLayout(FeeInvoiceLayout layout, string language)
    {
        var pdf = Encoding.Latin1.GetString(new FeeInvoiceRenderer().RenderMany([Invoice(layout, language), Invoice(layout, language)]));

        pdf.ShouldStartWith("%PDF");
        pdf.ShouldContain("/Count 2");
        pdf.ShouldContain("/FontFile2");
    }

    [Test]
    public void ShouldPrintTheChallanInLandscape()
    {
        var pdf = Encoding.Latin1.GetString(new FeeInvoiceRenderer().Render(Invoice(FeeInvoiceLayout.PakistanBankChallan, "en")));

        pdf.ShouldContain("/MediaBox [0 0 842 595]");
    }

    [Test]
    public void ShouldKeepAChallanWithManyFeeHeadsOnOnePage()
    {
        var lines = Enumerable.Range(1, 60).Select(i => new FeeInvoicePdfLine($"Head {i}", 10, 0, 10, 0)).ToList();
        var invoice = Invoice(FeeInvoiceLayout.PakistanBankChallan, "en") with { Lines = lines };

        var pdf = Encoding.Latin1.GetString(new FeeInvoiceRenderer().Render(invoice));

        pdf.ShouldContain("/Count 1");
    }

    [Test]
    public void ShouldEncodeTheFiveZatcaFieldsInOrder()
    {
        var issuedAt = new DateTimeOffset(2026, 4, 25, 18, 30, 0, TimeSpan.FromHours(3));

        var payload = ZatcaQrPayload.Encode("مدرسة النور", "310122393500003", issuedAt, 1150m, 150m);

        Fields(payload).ShouldBe(
        [
            (1, "مدرسة النور"),
            (2, "310122393500003"),
            (3, "2026-04-25T15:30:00Z"),
            (4, "1150.00"),
            (5, "150.00"),
        ]);
    }

    [Test]
    public void ShouldCutAVeryLongSellerNameAtAWholeCharacter()
    {
        var payload = ZatcaQrPayload.Encode(new string('م', 200), "310122393500003", DateTimeOffset.UnixEpoch, 1m, 0m);

        Fields(payload)[0].Value.ShouldBe(new string('م', 127));
    }

    private static List<(int Tag, string Value)> Fields(string payload)
    {
        var bytes = Convert.FromBase64String(payload);
        var fields = new List<(int, string)>();
        for (var at = 0; at < bytes.Length; at += 2 + bytes[at + 1])
        {
            fields.Add((bytes[at], Encoding.UTF8.GetString(bytes, at + 2, bytes[at + 1])));
        }

        return fields;
    }

    private static FeeInvoicePdfModel Invoice(FeeInvoiceLayout layout, string language) => new(
        "مدرسة النور",
        "INV-2026-000001",
        "2026-2027",
        "2026-04",
        new DateOnly(2026, 4, 30),
        Gross: 1000m,
        Discount: 0m,
        Net: 1150m,
        LateFine: 0m,
        Paid: 0m,
        Balance: 1150m,
        FeeInvoiceStatus.Issued,
        [new FeeInvoicePdfLine("Tuition", 1000m, 0m, 1150m, 150m)],
        Tax: 150m,
        PreviousArrears: 200m,
        new FeeInvoicePdfContext(layout, language, "Test Student", "310122393500003", DateTimeOffset.UnixEpoch, "SAR", 2));
}
