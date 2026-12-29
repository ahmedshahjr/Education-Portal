using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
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
        var (school, campus) = await FeePostingFixtures.SetUpSchoolAsync("Post Once", "post-once.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await FeePostingFixtures.AdmitAsync("Ali", "Khan", "+15555550501", "Class 1", campus);
        await FeePostingFixtures.AdmitAsync("Omar", "Ali", "+15555550502", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var first = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });
        var second = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });

        first.Posted.ShouldBe(2);
        first.Failed.ShouldBe(0);
        second.Posted.ShouldBe(0);

        var postings = await FeePostingFixtures.ReadPostingsAsync(school.Id);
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
        var (school, campus) = await FeePostingFixtures.SetUpSchoolAsync("Post Missing", "post-missing.localhost");
        await FeePostingFixtures.AdmitAsync("Zara", "Noor", "+15555550503", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-05" });

        var result = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });

        result.Posted.ShouldBe(0);
        result.Failed.ShouldBe(1);
        var postings = await FeePostingFixtures.ReadPostingsAsync(school.Id);
        postings.Single().Status.ShouldBe(FeePostingStatus.Failed);
        postings.Single().Attempts.ShouldBe(1);
        postings.Single().LastError.ShouldNotBeNullOrWhiteSpace();
        postings.Single().JournalEntryId.ShouldBeNull();
    }

    [Test]
    public async Task ShouldKeepThePostingsOfALockedCampusQueued()
    {
        var (school, campus) = await FeePostingFixtures.SetUpSchoolAsync("Post Locked", "post-locked.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await FeePostingFixtures.AdmitAsync("Ali", "Khan", "+15555550504", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });
        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.AccountingVouchers,
            CutoffDate = DateOnly.FromDateTime(FeePostingFixtures.Now.UtcDateTime),
        });

        var locked = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });
        var nextDay = await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now.AddDays(1) });

        locked.ShouldBe(new PostFeePostingsResult(0, 0));
        nextDay.ShouldBe(new PostFeePostingsResult(1, 0));
        (await ReadFeeEntriesAsync(school.Id)).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseASecondWriterOfAPostingAlreadyPosted()
    {
        var (school, campus) = await FeePostingFixtures.SetUpSchoolAsync("Post Race", "post-race.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await FeePostingFixtures.AdmitAsync("Ali", "Khan", "+15555550507", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stale = await context.FeePostings.SingleAsync(p => p.SchoolId == school.Id);

        await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });
        stale.MarkPosted(null);

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => context.SaveChangesAsync());
        (await FeePostingFixtures.ReadPostingsAsync(school.Id)).Single().JournalEntryId.ShouldNotBeNull();
    }

    private static async Task<List<JournalEntry>> ReadFeeEntriesAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.SchoolId == schoolId && e.Source == JournalSource.Fees).ToListAsync();
    }
}
