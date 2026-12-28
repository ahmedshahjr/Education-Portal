using System.Text;
using EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Documents;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The Transfer Certificate PDF (EDP-30): the bytes are a valid one-page PDF that carries the certificate's text.</summary>
public class TransferCertificateRendererTests
{
    [Test]
    public void ShouldWriteAPdfThatCarriesTheCertificateText()
    {
        var text = Encoding.ASCII.GetString(new PdfSharpTransferCertificateRenderer().Render(Certificate()));

        text.ShouldStartWith("%PDF-1.4");
        text.ShouldContain("%%EOF");
        text.ShouldContain("/Count 1");
        text.ShouldContain("(Certificate number: TC-2026-0001)");
        text.ShouldContain("(Student: Ali Khan)");
        text.ShouldContain("(Left on: 2026-05-01)");
        text.ShouldContain("(Reason for leaving: Withdrawn)");
    }

    [Test]
    public void ShouldSayThatTheStudentHasNotLeftYetWhenThereIsNoLeavingDate()
    {
        var text = Encoding.ASCII.GetString(new PdfSharpTransferCertificateRenderer().Render(Certificate(hasLeft: false)));

        text.ShouldContain("(Left on: not yet)");
    }

    [Test]
    public void ShouldNameATransferOutAsTransferredOut()
    {
        var text = Encoding.ASCII.GetString(new PdfSharpTransferCertificateRenderer().Render(Certificate(status: StudentStatus.TransferredOut)));

        text.ShouldContain("(Reason for leaving: Transferred out)");
    }

    private static TransferCertificateDocumentDto Certificate(bool hasLeft = true, StudentStatus status = StudentStatus.Withdrawn) => new(
        "Green Valley School",
        "Ali Khan",
        new DateOnly(2026, 4, 1),
        hasLeft ? new DateOnly(2026, 5, 1) : null,
        status,
        "TC-2026-0001",
        new DateOnly(2026, 5, 1));
}
