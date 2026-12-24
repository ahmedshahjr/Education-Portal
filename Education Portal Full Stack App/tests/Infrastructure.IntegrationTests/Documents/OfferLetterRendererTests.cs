using System.Text;
using EducationPortal.Application.Admissions.Queries.GetOfferLetter;
using EducationPortal.Infrastructure.Documents;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The admission offer letter PDF (EDP-29): the bytes are a valid one-page PDF that carries the letter's text.</summary>
public class OfferLetterRendererTests
{
    [Test]
    public void ShouldWriteAPdfThatCarriesTheLetterText()
    {
        var bytes = new PdfSharpOfferLetterRenderer().Render(Letter(studentName: "Ali Khan"));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-1.4");
        text.ShouldContain("%%EOF");
        text.ShouldContain("/Count 1");
        text.ShouldContain("(Student: Ali Khan)");
        text.ShouldContain("(Admission number: ADM-MAIN-2027-0001)");
        text.ShouldContain("(Academic year: 2027)");
        text.ShouldContain("(Green Valley School offers admission to the student named above.)");
    }

    [Test]
    public void ShouldEscapeTheCharactersThatEndAPdfString()
    {
        var bytes = new PdfSharpOfferLetterRenderer().Render(Letter(studentName: @"Ali (Khan) \ Jr"));

        Encoding.ASCII.GetString(bytes).ShouldContain(@"(Student: Ali \(Khan\) \\ Jr)");
    }

    private static OfferLetterDto Letter(string studentName = "Ali Khan") => new(
        "Green Valley School",
        "Main campus",
        studentName,
        "ADM-MAIN-2027-0001",
        "2027");
}
