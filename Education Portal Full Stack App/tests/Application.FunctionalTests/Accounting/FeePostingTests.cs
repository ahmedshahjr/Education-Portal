using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.CreateFeeSchedule;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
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
/// The general ledger posting of fee receivables (EDP-46): each billed invoice becomes one balanced journal entry, posted once
/// even when the job runs again, and a school without the chart's accounts keeps the posting failed with its reason. The school
/// must have the Accounting module (SEC-AUTHZ-04).
/// </summary>
public class FeePostingTests : TestBase
{
    [Test]
    public async Task ShouldPostEachBilledInvoiceOnceAsABalancedJournalEntry()
    {
        var (school, campus) = await SetUpSchoolAsync("Post Once", "post-once.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await AdmitAsync("Ali", "Khan", "+15555550501", "Class 1", campus);
        await AdmitAsync("Omar", "Ali", "+15555550502", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var first = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = Now });
        var second = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = Now });

        first.Posted.ShouldBe(2);
        first.Failed.ShouldBe(0);
        second.Posted.ShouldBe(0);

        var postings = await ReadPostingsAsync(school.Id);
        postings.Count.ShouldBe(2);
        postings.ShouldAllBe(p => p.Status == FeePostingStatus.Posted && p.JournalEntryId != null && p.LastError == null);

        var entries = await ReadFeeEntriesAsync(school.Id);
        entries.Count.ShouldBe(2);
        entries.ShouldAllBe(e => e.Source == JournalSource.Fees && e.Status == JournalStatus.Posted && e.Amount == 1000m);
        entries.ShouldAllBe(e => e.Lines.Count == 2 && e.Lines.Sum(l => l.Debit) == e.Lines.Sum(l => l.Credit));
    }

    [Test]
    public async Task ShouldKeepThePostingFailedWithItsReasonWhenTheChartIsMissing()
    {
        var (school, campus) = await SetUpSchoolAsync("Post Missing", "post-missing.localhost");
        await AdmitAsync("Zara", "Noor", "+15555550503", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-05" });

        var result = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = Now });

        result.Posted.ShouldBe(0);
        result.Failed.ShouldBe(1);
        var postings = await ReadPostingsAsync(school.Id);
        postings.Single().Status.ShouldBe(FeePostingStatus.Failed);
        postings.Single().Attempts.ShouldBe(1);
        postings.Single().LastError.ShouldNotBeNullOrWhiteSpace();
        postings.Single().JournalEntryId.ShouldBeNull();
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

    private static async Task<List<FeePosting>> ReadPostingsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeePostings.AsNoTracking().Where(p => p.SchoolId == schoolId).OrderBy(p => p.Id).ToListAsync();
    }

    private static async Task<List<JournalEntry>> ReadFeeEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Fees).ToListAsync();
    }
}
