using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Enums;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The section a student is enrolled in, on the fee invoice list row for the invoice's academic year (EDP-41).</summary>
public class FeeInvoiceSectionTests : TestBase
{
    [Test]
    public async Task ShouldShowTheSectionOfTheStudentsEnrolmentForTheInvoiceYear()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Invoice Sections", "invoice-sections.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550911", "Class 1", campus);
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
        await TestApp.SendAsync(new CreateSectionCommand { ClassOfferingId = offering, Name = "A" });
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering });
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var rows = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus });

        rows.ShouldHaveSingleItem().Section.ShouldBe("A");
    }

    [Test]
    public async Task ShouldLeaveTheSectionBlankWhenTheStudentIsNotEnrolledThatYear()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Invoice No Section", "invoice-no-section.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sara", "Noor", "+15555550912", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var rows = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus });

        rows.ShouldHaveSingleItem().Section.ShouldBeNull();
    }
}
