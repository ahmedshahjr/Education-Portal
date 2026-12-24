using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Accounting.Commands.RetryFailedPostings;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetPostingQueue;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Modules.Commands.UpdateModule;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The sub-ledger posting queue (EDP-46): the queue lists fee postings with their status and reason, filters them, and a retry posts a
/// failed invoice once the chart has its accounts, exactly once. The queue needs the Accounting module and the view right; the retry needs
/// the edit right.
/// </summary>
public class PostingQueueTests : TestBase
{
    [Test]
    public async Task ShouldListAFailedInvoicePostingWithItsReasonAndFilterByStatus()
    {
        var (_, campus) = await FeePostingFixtures.SetUpSchoolAsync("Queue List", "queue-list.localhost");
        await FeePostingFixtures.AdmitAsync("Ali", "Khan", "+15555550601", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-06" });
        await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });

        var queue = await TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery());

        var item = queue.Single();
        item.Source.ShouldBe("Fees");
        item.EventType.ShouldBe("Invoice");
        item.CampusId.ShouldBe(campus);
        item.Status.ShouldBe(FeePostingStatus.Failed);
        item.Attempts.ShouldBe(1);
        item.LastError.ShouldNotBeNullOrWhiteSpace();
        item.VoucherId.ShouldBeNull();

        (await TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery { Status = FeePostingStatus.Posted })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery { Status = FeePostingStatus.Failed })).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldPostAFailedInvoiceOnceTheChartExistsAndNotAgain()
    {
        var (school, campus) = await FeePostingFixtures.SetUpSchoolAsync("Queue Retry", "queue-retry.localhost");
        await FeePostingFixtures.AdmitAsync("Zara", "Noor", "+15555550602", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-07" });
        await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = FeePostingFixtures.Now });
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());

        var retried = await TestApp.SendAsync<RetryFailedPostingsResult>(new RetryFailedPostingsCommand());
        retried.ShouldBe(new RetryFailedPostingsResult(1, 0));

        var postings = await FeePostingFixtures.ReadPostingsAsync(school.Id);
        postings.Single().Status.ShouldBe(FeePostingStatus.Posted);
        postings.Single().JournalEntryId.ShouldNotBeNull();

        (await TestApp.SendAsync<RetryFailedPostingsResult>(new RetryFailedPostingsCommand())).ShouldBe(new RetryFailedPostingsResult(0, 0));
        var queue = await TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery());
        queue.Single().Status.ShouldBe(FeePostingStatus.Posted);
        queue.Single().VoucherNumber.ShouldNotBeNullOrWhiteSpace();
        queue.Single().VoucherId.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseTheQueueAndTheRetryWhileTheAccountingModuleIsSwitchedOff()
    {
        var (school, _) = await FeePostingFixtures.SetUpSchoolAsync("Queue Module", "queue-module.localhost");

        // Accounting is a Core module, so no school can switch it off for itself. The master switches it off for every school.
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = false });
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery()));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<RetryFailedPostingsResult>(new RetryFailedPostingsCommand()));

        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = true });
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery());
    }

    [Test]
    public async Task ShouldRefuseTheQueueAndTheRetryToAUserWithoutTheAccountingRights()
    {
        var (school, _) = await FeePostingFixtures.SetUpSchoolAsync("Queue Rights", "queue-rights.localhost");
        await TestApp.RunAsUserAsync(school.Id, "viewer@queue-rights.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<PostingQueueItemDto>>(new GetPostingQueueQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<RetryFailedPostingsResult>(new RetryFailedPostingsCommand()));
    }
}
