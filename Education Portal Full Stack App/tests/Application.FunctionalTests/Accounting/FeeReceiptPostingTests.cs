using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeeReceiptPostings;
using EducationPortal.Application.Accounting.Commands.PostFeeReversalPostings;
using EducationPortal.Application.Fees.Commands.ReverseFeeReceipt;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The general ledger outbox for counter receipts (EDP-42): a payment queues its receipt in the same save, the ledger job posts it
/// once as a balanced cash receipt, and a school without the chart's accounts keeps it failed with the reason.
/// </summary>
public class FeeReceiptPostingTests : TestBase
{
    [Test]
    public async Task ShouldPostAPaymentOnceAsABalancedCashReceipt()
    {
        var (school, campus) = await SetUpSchoolAsync("Receipt Post", "receipt-post.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var first = await TestApp.SendAsync<PostFeeReceiptPostingsResult>(new PostFeeReceiptPostingsCommand { Now = Now });
        var second = await TestApp.SendAsync<PostFeeReceiptPostingsResult>(new PostFeeReceiptPostingsCommand { Now = Now });

        first.Posted.ShouldBe(1);
        first.Failed.ShouldBe(0);
        second.Posted.ShouldBe(0);

        var postings = await ReadPostingsAsync(school.Id);
        postings.Single().Status.ShouldBe(FeePostingStatus.Posted);
        postings.Single().JournalEntryId.ShouldNotBeNull();

        var entries = await ReadReceiptEntriesAsync(school.Id);
        entries.Single().Source.ShouldBe(JournalSource.Fees);
        entries.Single().Amount.ShouldBe(400m);
        entries.Single().Lines.Count.ShouldBe(2);
        entries.Single().Lines.Sum(l => l.Debit).ShouldBe(entries.Single().Lines.Sum(l => l.Credit));
        var cash = await AccountIdAsync(school.Id, "1101");
        var receivable = await AccountIdAsync(school.Id, "1201");
        entries.Single().Lines.Single(l => l.Debit > 0).LedgerAccountId.ShouldBe(cash);
        entries.Single().Lines.Single(l => l.Credit > 0).LedgerAccountId.ShouldBe(receivable);
    }

    [Test]
    public async Task ShouldReverseTheLedgerEntryOfAReversedReceiptOnce()
    {
        var (school, campus) = await SetUpSchoolAsync("Receipt Reverse", "receipt-reverse.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await AdmitAsync("Ali", "Khan", "+15555550803", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var payment = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));
        await TestApp.SendAsync<PostFeeReceiptPostingsResult>(new PostFeeReceiptPostingsCommand { Now = Now });
        await TestApp.RunAsUserAsync(school.Id, "approver@receipt-reverse.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new ReverseFeeReceiptCommand { ReceiptId = payment.ReceiptId, Reason = "Wrong amount" });

        var first = await TestApp.SendAsync<int>(new PostFeeReversalPostingsCommand { Now = Now });
        var second = await TestApp.SendAsync<int>(new PostFeeReversalPostingsCommand { Now = Now });

        first.ShouldBe(1);
        second.ShouldBe(0);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var entries = await context.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.SchoolId == school.Id).OrderBy(e => e.Id).ToListAsync();
        entries.Count.ShouldBe(2);
        entries[0].Status.ShouldBe(JournalStatus.Reversed);
        entries[1].ReversesId.ShouldBe(entries[0].Id);
        entries[1].Lines.Single(l => l.Debit > 0).LedgerAccountId.ShouldBe(await AccountIdAsync(school.Id, "1201"));
    }

    [Test]
    public async Task ShouldKeepTheReceiptFailedWithItsReasonWhenTheChartIsMissing()
    {
        var (school, campus) = await SetUpSchoolAsync("Receipt Missing", "receipt-missing.localhost");
        await AdmitAsync("Zara", "Noor", "+15555550802", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        var result = await TestApp.SendAsync<PostFeeReceiptPostingsResult>(new PostFeeReceiptPostingsCommand { Now = Now });

        result.Posted.ShouldBe(0);
        result.Failed.ShouldBe(1);
        var posting = (await ReadPostingsAsync(school.Id)).Single();
        posting.Status.ShouldBe(FeePostingStatus.Failed);
        posting.Attempts.ShouldBe(1);
        posting.LastError.ShouldNotBeNullOrWhiteSpace();
        posting.JournalEntryId.ShouldBeNull();
    }

    private static readonly DateTimeOffset Now = new(2026, 4, 10, 6, 0, 0, TimeSpan.Zero);

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", name, ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync(name, domain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles, ModuleCode.Accounting]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await CampusOfAsync(school.Id);
        var head = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = "TUITION", Name = "Tuition", TaxClassification = FeeTaxClassification.ZeroRated });
        await TestApp.SendAsync<Guid>(new CreateFeeScheduleCommand
        {
            CampusId = campus,
            AcademicYear = "2026-27",
            Level = ClassLevel.Class1,
            FeeHeadId = head,
            Amount = 1000m,
            DueDay = 5,
            LateFeePerDay = 2m,
            LateFeeCap = 50m,
            SiblingDiscountPercent = 0m,
        });
        return (school, campus);
    }

    private static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone, string classApplied, Guid campus)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Emirati",
            Address = "1 Test Road",
            City = "Dubai",
            ClassApplied = classApplied,
            GuardianPhone = guardianPhone,
            AdmissionDate = new DateOnly(2026, 3, 1),
        });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = student, CampusIds = [campus] });
        return student;
    }

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<List<FeeReceiptPosting>> ReadPostingsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeeReceiptPostings.AsNoTracking().Where(p => p.SchoolId == schoolId).OrderBy(p => p.Id).ToListAsync();
    }

    private static async Task<List<JournalEntry>> ReadReceiptEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.JournalEntries.AsNoTracking()
            .Include(e => e.Lines)
            .Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Fees && e.Narration.StartsWith("Fee receipt"))
            .ToListAsync();
    }

    private static async Task<int> AccountIdAsync(int schoolId, string code)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.LedgerAccounts.Where(a => a.SchoolId == schoolId && a.Code == code).Select(a => a.Id).SingleAsync();
    }
}
