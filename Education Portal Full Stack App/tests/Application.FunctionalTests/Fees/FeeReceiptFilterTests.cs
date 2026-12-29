using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Fees.Queries.GetFeeReceipts;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The date, payment mode and section filters of the counter receipts list (EDP-42).</summary>
public class FeeReceiptFilterTests : TestBase
{
    [Test]
    public async Task ShouldFilterReceiptsByPaymentModeAndReceivedDate()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Filters", "receipt-filters.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550941", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus })).Single();
        await TestApp.SendAsync(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, Method = PaymentMethod.Cash })).ShouldHaveSingleItem();
        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, Method = PaymentMethod.BankTransfer })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, From = Day(2026, 4, 10), To = Day(2026, 4, 10) })).ShouldHaveSingleItem();
        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, From = Day(2026, 4, 11) })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, To = Day(2026, 4, 9) })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldFilterReceiptsBySectionOfTheStudent()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Section", "receipt-section.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550942", "Class 1", campus);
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
        var invoice = (await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus })).Single();
        await TestApp.SendAsync(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, Section = "A" })).ShouldHaveSingleItem().Section.ShouldBe("A");
        (await TestApp.SendAsync<IReadOnlyList<FeeReceiptDto>>(new GetFeeReceiptsQuery { CampusId = campus, Section = "B" })).ShouldBeEmpty();
    }

    private static DateTimeOffset Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);
}
