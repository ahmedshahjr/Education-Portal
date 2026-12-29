using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeStudentLedger;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The student fee ledger opened from the aging report (EDP-42): lines, running balance, the campus rule and the names rule.</summary>
public class FeeStudentLedgerTests : TestBase
{
    [Test]
    public async Task ShouldListInvoicesAndReceiptsWithTheRunningBalance()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Lines", "ledger-lines.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Zain", "Akbar", "+15555550921", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var ledger = await TestApp.SendAsync<FeeStudentLedgerDto>(new GetFeeStudentLedgerQuery { StudentId = student });

        ledger.StudentId.ShouldBe(student);
        ledger.Entries.Count.ShouldBe(2);
        ledger.Entries[0].Kind.ShouldBe(FeeLedgerKinds.Invoice);
        ledger.Entries[0].Debit.ShouldBe(1000m);
        ledger.Entries[0].RunningBalance.ShouldBe(1000m);
        ledger.Entries[1].Kind.ShouldBe(FeeLedgerKinds.Receipt);
        ledger.Entries[1].Credit.ShouldBe(400m);
        ledger.Entries[1].RunningBalance.ShouldBe(600m);
        ledger.Balance.ShouldBe(600m);
        ledger.CurrencyCode.ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task ShouldDateAnInvoiceBilledAheadOnTheDayItWasRaisedSoItsPaymentFollowsIt()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Advance", "ledger-advance.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Omar", "Aziz", "+15555550924", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2027-03");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m) with { ReceivedOn = today });

        var ledger = await TestApp.SendAsync<FeeStudentLedgerDto>(new GetFeeStudentLedgerQuery { StudentId = student });

        ledger.Entries[0].Kind.ShouldBe(FeeLedgerKinds.Invoice);
        ledger.Entries[0].Date.ShouldBeLessThanOrEqualTo(today);
        ledger.Entries.Select(e => e.RunningBalance).ShouldBe([1000m, 600m]);
    }

    [Test]
    public async Task ShouldShowNoLinesForAUserWithoutTheStudentsCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Denied", "ledger-denied.localhost");
        var student = await CollectFeePaymentTests.AdmitAsync("Ibrahim", "Shah", "+15555550922", "Class 1", campus);
        await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@ledger-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        var ledger = await TestApp.SendAsync<FeeStudentLedgerDto>(new GetFeeStudentLedgerQuery { StudentId = student });

        ledger.Entries.ShouldBeEmpty();
        ledger.Balance.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldNotShowLedgerOfAnotherSchoolsStudent()
    {
        var (_, campusA) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Tenant A", "ledger-tenant-a.localhost");
        var studentA = await CollectFeePaymentTests.AdmitAsync("Malik", "Raza", "+15555550923", "Class 1", campusA);
        var (schoolB, _) = await CollectFeePaymentTests.SetUpSchoolAsync("Ledger Tenant B", "ledger-tenant-b.localhost", "PK", "PKR", "Asia/Karachi");
        TestApp.UseTenant(schoolB.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<FeeStudentLedgerDto>(new GetFeeStudentLedgerQuery { StudentId = studentA }));
    }
}
