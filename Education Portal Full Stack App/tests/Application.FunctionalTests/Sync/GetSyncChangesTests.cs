using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Application.Sync.Queries.GetSyncChanges;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

[TestFixture]
public class GetSyncChangesTests : TestBase
{
    [Test]
    public async Task ShouldPullOnlyTheInvoicesChangedAfterTheWatermark()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Pull Changes", "pull-changes.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Amal", "Noor", "+15555550805", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var first = await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus });
        var watermark = first.Watermark.ShouldNotBeNull();
        first.Changes.Single().FeeInvoiceId.ShouldBe(invoice.Id);
        first.Changes.Single().Paid.ShouldBe(0m);

        var quiet = await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus, Since = watermark });
        quiet.Changes.ShouldBeEmpty();
        quiet.Watermark.ShouldBe(watermark);

        await TestApp.SendAsync<ApplySyncBatchResult>(new ApplySyncBatchCommand
        {
            BatchId = Guid.NewGuid(),
            Operations =
            [
                new SyncFeePaymentOperation
                {
                    ClientOperationId = Guid.NewGuid(),
                    InvoiceId = invoice.Id,
                    Amount = 250m,
                    Method = PaymentMethod.Cash,
                    ReceivedOn = new DateOnly(2026, 4, 15),
                },
            ],
        });

        var changed = await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus, Since = watermark });
        var row = changed.Changes.Single();
        row.FeeInvoiceId.ShouldBe(invoice.Id);
        row.Paid.ShouldBe(250m);
        row.ChangedAt.ShouldBeGreaterThan(watermark);
        changed.Watermark.ShouldBe(row.ChangedAt);
    }

    [Test]
    public async Task ShouldWriteABatchLineForEachPushAndEachPull()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Pull Log", "pull-log.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Bilal", "Iqbal", "+15555550806", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var batchId = Guid.NewGuid();

        await TestApp.SendAsync<ApplySyncBatchResult>(new ApplySyncBatchCommand
        {
            BatchId = batchId,
            Operations = [new SyncFeePaymentOperation { ClientOperationId = Guid.NewGuid(), InvoiceId = invoice.Id, Amount = 100m, Method = PaymentMethod.Cash, ReceivedOn = new DateOnly(2026, 4, 15) }],
        });
        await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus });

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logs = await context.SyncBatchLogs.Where(l => l.SchoolId == school.Id).OrderBy(l => l.Id).ToListAsync();

        logs.Count.ShouldBe(2);
        var push = logs[0];
        push.Direction.ShouldBe(SyncDirection.Push);
        push.BatchId.ShouldBe(batchId);
        push.OperationCount.ShouldBe(1);
        push.AppliedCount.ShouldBe(1);
        push.RejectedCount.ShouldBe(0);
        var pull = logs[1];
        pull.Direction.ShouldBe(SyncDirection.Pull);
        pull.BatchId.ShouldBeNull();
        pull.OperationCount.ShouldBe(1);
    }

    [Test]
    public async Task ShouldNotFindACampusOfAnotherSchool()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Pull Mine", "pull-mine.localhost");
        var (_, otherCampus) = await CollectFeePaymentTests.SetUpSchoolAsync("Pull Theirs", "pull-theirs.localhost", "SA", "SAR", "Asia/Riyadh");

        // The tenant is now the second school, so the first school's campus is not found.
        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() => TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = campus }));
        (await TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = otherCampus })).Changes.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseThePullWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Pull Module Off", "pull-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@pull-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<SyncChangesDto>(new GetSyncChangesQuery { CampusId = Guid.NewGuid() }));
    }
}
