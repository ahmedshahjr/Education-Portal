using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>Narrowing bulk billing and the invoice list to a grade and a section (EDP-41).</summary>
public class FeeInvoiceClassFilterTests : TestBase
{
    [Test]
    public async Task ShouldBillAndListOnlyTheChosenSection()
    {
        var campus = await SetUpTwoSectionsAsync("Class Section", "class-section.localhost", "+1555555092");

        var billed = await BillAsync(campus, level: null, section: "A");

        billed.Created.ShouldBe(1);
        (await BillAsync(campus, level: null, section: "B")).Created.ShouldBe(1);
        (await ListAsync(campus, level: null, section: "A")).ShouldHaveSingleItem().Section.ShouldBe("A");
        (await ListAsync(campus, level: null, section: "B")).ShouldHaveSingleItem().Section.ShouldBe("B");
    }

    [Test]
    public async Task ShouldBillOnlyTheChosenGradeAndTheRestLater()
    {
        var campus = await SetUpTwoSectionsAsync("Class Grade", "class-grade.localhost", "+1555555093");

        (await BillAsync(campus, ClassLevel.Class2, section: null)).Created.ShouldBe(0);
        (await BillAsync(campus, ClassLevel.Class1, section: null)).Created.ShouldBe(2);
        (await ListAsync(campus, ClassLevel.Class1, section: null)).Count.ShouldBe(2);
        (await ListAsync(campus, ClassLevel.Class2, section: null)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseASectionNameThatIsTooLong()
    {
        var validator = new BillFeesCommandValidator();

        var result = await validator.ValidateAsync(new BillFeesCommand
        {
            CampusId = Guid.NewGuid(),
            AcademicYear = "2026-27",
            BillingPeriod = "2026-04",
            Section = new string('x', 51),
        });

        result.IsValid.ShouldBeFalse();
    }

    private static async Task<Guid> SetUpTwoSectionsAsync(string name, string domain, string phonePrefix)
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync(name, domain);
        var offering = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
        var sectionA = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offering, Name = "A" });
        var sectionB = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offering, Name = "B" });
        var first = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", phonePrefix + "1", "Class 1", campus);
        var second = await CollectFeePaymentTests.AdmitAsync("Sara", "Noor", phonePrefix + "2", "Class 1", campus);
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = first, ClassOfferingId = offering });
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = second, ClassOfferingId = offering });
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = sectionA, StudentIds = [first] });
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = sectionB, StudentIds = [second] });
        return campus;
    }

    private static Task<BillFeesResult> BillAsync(Guid campus, ClassLevel? level, string? section) =>
        TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04", Level = level, Section = section });

    private static Task<IReadOnlyList<FeeInvoiceDto>> ListAsync(Guid campus, ClassLevel? level, string? section) =>
        TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus, Level = level, Section = section });
}
