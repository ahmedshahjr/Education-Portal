using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Application.Sync.Queries.GetSyncChanges;
using EducationPortal.Application.Sync.Queries.GetSyncStatus;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

[TestFixture]
public class GetSyncStatusTests : TestBase
{
    [Test]
    public async Task ShouldShowTheLastPushAndPullAndTheRecentBatchesNewestFirst()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Status Campus", "status-campus.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Hana", "Siddiqui", "+15555550807", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<ApplySyncBatchResult>(new ApplySyncBatchCommand
        {
            BatchId = Guid.NewGuid(),
            Operations = [new SyncFeePaymentOperation { ClientOperationId = Guid.NewGuid(), InvoiceId = invoice.Id, Amount = 100m, Method = PaymentMethod.Cash, ReceivedOn = new DateOnly(2026, 4, 15) }],
        });
        await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus });

        var status = await TestApp.SendAsync<SyncStatusDto>(new GetSyncStatusQuery { CampusId = campus });

        status.LastPushAt.ShouldNotBeNull();
        status.LastPullAt.ShouldNotBeNull();
        status.LastPullAt.Value.ShouldBeGreaterThanOrEqualTo(status.LastPushAt.Value);
        status.RecentBatches.Count.ShouldBe(2);
        status.RecentBatches[0].Direction.ShouldBe(SyncDirection.Pull);
        status.RecentBatches[1].Direction.ShouldBe(SyncDirection.Push);
        status.RecentBatches[1].AppliedCount.ShouldBe(1);
    }

    [Test]
    public async Task ShouldNotFindACampusOfAnotherSchool()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Status Mine", "status-mine.localhost");
        var (_, otherCampus) = await CollectFeePaymentTests.SetUpSchoolAsync("Status Theirs", "status-theirs.localhost", "SA", "SAR", "Asia/Riyadh");

        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() => TestApp.SendAsync<SyncStatusDto>(new GetSyncStatusQuery { CampusId = campus }));
        (await TestApp.SendAsync<SyncStatusDto>(new GetSyncStatusQuery { CampusId = otherCampus })).RecentBatches.ShouldBeEmpty();
    }
}
