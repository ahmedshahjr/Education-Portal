using System.Text;
using EducationPortal.Application.ExitClearances.Queries.GetNoDuesCertificate;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Documents;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Documents;

/// <summary>The No-Dues certificate PDF of a staff exit (EDP-54): the bytes are a valid one-page PDF that carries the text.</summary>
public class NoDuesCertificateRendererTests
{
    [Test]
    public void ShouldWriteAPdfThatCarriesTheCertificateText()
    {
        var bytes = new PdfSharpNoDuesCertificateRenderer().Render(Certificate(staffName: "Ali Khan"));

        var text = Encoding.ASCII.GetString(bytes);
        text.ShouldStartWith("%PDF-1.4");
        text.ShouldContain("%%EOF");
        text.ShouldContain("/Count 1");
        text.ShouldContain("(Staff member: Ali Khan)");
        text.ShouldContain("(Library: cleared on 2026-12-18 - returned all books)");
        text.ShouldContain("(Loans: not cleared)");
    }

    [Test]
    public void ShouldEscapeTheCharactersThatEndAPdfString()
    {
        var bytes = new PdfSharpNoDuesCertificateRenderer().Render(Certificate(staffName: @"Ali (Khan) \ Jr"));

        Encoding.ASCII.GetString(bytes).ShouldContain(@"(Staff member: Ali \(Khan\) \\ Jr)");
    }

    [Test]
    public void ShouldReplaceCharactersOutsideWinAnsiWithAQuestionMark()
    {
        var bytes = new PdfSharpNoDuesCertificateRenderer().Render(Certificate(staffName: "علی Khan"));

        Encoding.ASCII.GetString(bytes).ShouldContain("(Staff member: ??? Khan)");
    }

    [Test]
    public void ShouldWriteTheCompletionLineOnlyWhenTheExitIsCompleted()
    {
        var completed = Encoding.ASCII.GetString(new PdfSharpNoDuesCertificateRenderer().Render(Certificate(completedAt: new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero))));
        var open = Encoding.ASCII.GetString(new PdfSharpNoDuesCertificateRenderer().Render(Certificate(completedAt: null)));

        completed.ShouldContain("(The exit was completed on 2026-12-20.)");
        open.ShouldContain("(The exit is not yet completed by the principal.)");
    }

    private static NoDuesCertificateDto Certificate(string staffName = "Ali Khan", DateTimeOffset? completedAt = null) => new(
        "Green Valley School",
        "Main campus",
        staffName,
        ExitType.Resignation,
        new DateOnly(2026, 12, 31),
        [
            new NoDuesDepartmentLine(ExitDepartment.Library, true, new DateTimeOffset(2026, 12, 18, 0, 0, 0, TimeSpan.Zero), "returned all books"),
            new NoDuesDepartmentLine(ExitDepartment.Inventory, true, new DateTimeOffset(2026, 12, 18, 0, 0, 0, TimeSpan.Zero), null),
            new NoDuesDepartmentLine(ExitDepartment.Loans, false, null, null),
        ],
        completedAt);
}
