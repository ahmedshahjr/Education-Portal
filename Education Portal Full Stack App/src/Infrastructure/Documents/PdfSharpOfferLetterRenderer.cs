using EducationPortal.Application.Admissions.Queries.GetOfferLetter;
using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Infrastructure.Documents;

/// <summary>
/// Draws the admission offer letter as a one-page PDF (see <see cref="SimplePdfDocument"/>). The text is WinAnsi: names in
/// Arabic or Urdu script are not shown correctly yet. The letter names a child, so nothing it draws is logged here.
/// </summary>
public sealed class PdfSharpOfferLetterRenderer : IOfferLetterRenderer
{
    public byte[] Render(OfferLetterDto letter)
    {
        var lines = new List<(string Text, bool Bold, int Size)>
        {
            (letter.SchoolName, true, 10),
            ("Offer of admission", true, 18),
            ("", false, 11),
            ($"Student: {letter.StudentName}", false, 11),
            ($"Admission number: {letter.AdmissionNumber}", false, 11),
            ($"Campus: {letter.CampusName}", false, 11),
            ($"Academic year: {letter.AcademicYear}", false, 11),
            ("", false, 11),
            ($"{letter.SchoolName} offers admission to the student named above.", false, 11),
        };

        return SimplePdfDocument.Build(lines, "Offer of admission");
    }
}
