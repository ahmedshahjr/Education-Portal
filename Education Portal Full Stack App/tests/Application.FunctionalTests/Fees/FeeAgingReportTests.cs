using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.ExportFeeAgingReport;
using EducationPortal.Application.Fees.Queries.GetFeeAgingReport;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The defaulter aging report (EDP-42): which balances count, the buckets, the campus rule and the CSV export.</summary>
public class FeeAgingReportTests : TestBase
{
    [Test]
    public async Task ShouldReportOneRowPerStudentWithTheBalanceInItsBucketAndLeaveOutPaidOnes()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Buckets", "aging-buckets.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550701", "Class 1", campus);
        var overdue = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var report = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery());

        report.Rows.Count.ShouldBe(1);
        report.Rows[0].StudentId.ShouldBe(student);
        report.Rows[0].StudentName.ShouldBe("Ali Khan");
        report.CurrencyCode.ShouldNotBeNullOrEmpty();
        report.Rows[0].Overdue61Plus.ShouldBe(1000m);
        report.Rows[0].Current.ShouldBe(0m);
        report.Rows[0].Overdue1To30.ShouldBe(0m);
        report.Rows[0].Overdue31To60.ShouldBe(0m);
        report.Rows[0].Total.ShouldBe(1000m);
        report.Buckets.Count.ShouldBe(4);
        var oldest = report.Buckets.Single(b => b.Bucket == FeeAgingReportBuilder.Bucket61Plus);
        oldest.Count.ShouldBe(1);
        oldest.Amount.ShouldBe(1000m);
        report.Buckets.Where(b => b.Bucket != FeeAgingReportBuilder.Bucket61Plus).ShouldAllBe(b => b.Count == 0 && b.Amount == 0m);

        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(overdue.Id, 1000m));

        var after = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery());
        after.Rows.ShouldBeEmpty();
        after.Buckets.ShouldAllBe(b => b.Count == 0);
    }

    [Test]
    public async Task ShouldShowNothingForAUserWhoHasNoCampusOfTheSchool()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Denied", "aging-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550702", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@aging-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        var report = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery());

        report.Rows.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldExportTheSameRowsAsCsv()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Export", "aging-export.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sami", "Rafi", "+15555550703", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var csv = await TestApp.SendAsync<string>(new ExportFeeAgingReportQuery());

        csv.ShouldStartWith("Student number,Section,Current,1-30,31-60,61+,Total\r\n");
        csv.ShouldContain(",0.00,0.00,0.00,1000.00,1000.00");
    }

    [Test]
    public async Task ShouldRefuseTheExportForAUserWithoutTheExportRight()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging No Export", "aging-no-export.localhost");
        await CollectFeePaymentTests.AdmitAsync("Lina", "Haq", "+15555550704", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "reader@aging-no-export.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<string>(new ExportFeeAgingReportQuery()));
    }

    [Test]
    public void ShouldWriteAFormulaValueAsTextSoASpreadsheetDoesNotRunIt()
    {
        ExportFeeAgingReportQueryHandler.CsvValue("=HYPERLINK(\"x\")").ShouldBe("\"'=HYPERLINK(\"\"x\"\")\"");
        ExportFeeAgingReportQueryHandler.CsvValue("+1").ShouldBe("'+1");
        ExportFeeAgingReportQueryHandler.CsvValue("INV-1").ShouldBe("INV-1");
    }

    [Test]
    public async Task ShouldPutBalancesNotYetDueInTheCurrentBucketAndAddOneStudentsBalancesTogether()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Current", "aging-current.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550702", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2027-06");

        var report = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery());

        report.Rows.Count.ShouldBe(1);
        report.Rows[0].StudentId.ShouldBe(student);
        report.Rows[0].Current.ShouldBe(1000m);
        report.Rows[0].Overdue61Plus.ShouldBe(1000m);
        report.Rows[0].Total.ShouldBe(2000m);
        var current = report.Buckets.Single(b => b.Bucket == FeeAgingReportBuilder.BucketCurrent);
        current.Count.ShouldBe(1);
        current.Amount.ShouldBe(1000m);
    }

    [Test]
    public async Task ShouldFilterByDateSectionAndBucketOfOneStudentOnly()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Filters", "aging-filters.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);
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
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2027-06");

        var inSectionA = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Section = "A" });
        var inSectionB = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Section = "B" });
        var oldest = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Bucket = FeeAgingReportBuilder.Bucket61Plus });
        var current = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Bucket = FeeAgingReportBuilder.BucketCurrent });

        inSectionA.Rows.ShouldHaveSingleItem().Section.ShouldBe("A");
        inSectionB.Rows.ShouldBeEmpty();
        oldest.Rows.ShouldHaveSingleItem().Total.ShouldBe(1000m);
        oldest.Rows[0].Current.ShouldBe(0m);
        current.Rows.ShouldHaveSingleItem().Current.ShouldBe(1000m);
        current.Rows[0].Overdue61Plus.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldKeepOnlyInvoicesDueInTheChosenWindow()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Window", "aging-window.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ayaan", "Qureshi", "+15555550901", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2027-06");

        var dueIn2027 = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery
        {
            CampusId = campus,
            DueFrom = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero),
        });
        var dueIn2026 = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery
        {
            CampusId = campus,
            DueTo = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
        });

        dueIn2027.Rows.ShouldHaveSingleItem().StudentId.ShouldBe(student);
        dueIn2027.Rows[0].Current.ShouldBe(1000m);
        dueIn2027.Rows[0].Overdue61Plus.ShouldBe(0m);
        dueIn2026.Rows.ShouldHaveSingleItem().Overdue61Plus.ShouldBe(1000m);
        dueIn2026.Rows[0].Current.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldFilterByTheModeOfTheLatestReceiptAndShowItOnEachRow()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Aging Mode", "aging-mode.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Hana", "Yusuf", "+15555550911", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var all = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus });
        var cash = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Method = PaymentMethod.Cash });
        var bank = await TestApp.SendAsync<FeeAgingReportDto>(new GetFeeAgingReportQuery { CampusId = campus, Method = PaymentMethod.BankTransfer });

        all.Rows.ShouldHaveSingleItem().LastPaymentMethod.ShouldBe("Cash");
        all.Rows[0].StudentId.ShouldBe(student);
        cash.Rows.ShouldHaveSingleItem().StudentId.ShouldBe(student);
        bank.Rows.ShouldBeEmpty();
    }
}
