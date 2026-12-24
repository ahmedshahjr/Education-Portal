using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.StudentStatusChanges.Queries.GetTransferCertificateDocument;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws an issued Transfer Certificate as a one-page PDF (see <see cref="SimplePdfDocument"/>). The text is WinAnsi: names in
/// Arabic or Urdu script are not shown correctly yet. The certificate holds personal data of a student, so nothing it draws is logged.
/// </summary>
public sealed class PdfSharpTransferCertificateRenderer : ITransferCertificateRenderer
{
    public byte[] Render(TransferCertificateDocumentDto certificate)
    {
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (certificate.SchoolName, true, 10),
            ("Transfer Certificate", true, 18),
            ("", false, 11),
            ($"Certificate number: {certificate.Number}", false, 11),
            ($"Student: {certificate.StudentName}", false, 11),
            ($"Admitted on: {Format(certificate.AdmissionDate)}", false, 11),
            ($"Left on: {(certificate.LeftOn is { } left ? Format(left) : "not yet")}", false, 11),
            ($"Reason for leaving: {(certificate.Status == StudentStatus.TransferredOut ? "Transferred out" : "Withdrawn")}", false, 11),
            ("", false, 11),
            ($"Issued on: {Format(certificate.IssuedOn)}", false, 11),
        };

        return SimplePdfDocument.Build(lines, "Transfer Certificate");
    }

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
