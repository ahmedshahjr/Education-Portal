using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// Fee receipt numbers (EDP-69): <c>RCP-{campus code}-{yyyyMM}-{sequence}</c>, one count per campus and month, shared by counter
/// payments and campus sync, and never repeated when payments are taken at once.
/// </summary>
public class ReceiptNumberingTests : TestBase
{
    [Test]
    public async Task ShouldNumberTheFirstReceiptOfAMonthWithTheCampusCodeAndSequenceOne()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt First", "receipt-first.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555551101", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var code = await CampusCodeAsync(campus);

        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        receipt.Number.ShouldBe($"RCP-{code}-202604-000001");
    }

    [Test]
    public async Task ShouldCountOnTheSameCampusWithinAMonth()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Count", "receipt-count.localhost");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555551102", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var code = await CampusCodeAsync(campus);

        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));
        var second = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));

        second.Number.ShouldBe($"RCP-{code}-202604-000002");
    }

    [Test]
    public async Task ShouldRestartTheCountInANewMonth()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Month", "receipt-month.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sara", "Ali", "+15555551103", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var code = await CampusCodeAsync(campus);

        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));
        var may = await TestApp.SendAsync<CollectFeePaymentResult>(
            CollectFeePaymentTests.Payment(invoice.Id, 100m) with { ReceivedOn = new DateOnly(2026, 5, 2) });

        may.Number.ShouldBe($"RCP-{code}-202605-000001");
    }

    [Test]
    public async Task ShouldContinueTheSameCountForAPaymentSyncedFromAPhone()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Sync", "receipt-sync.localhost");
        await CollectFeePaymentTests.AdmitAsync("Hina", "Khan", "+15555551104", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var code = await CampusCodeAsync(campus);

        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 100m));
        var synced = await TestApp.SendAsync<ApplySyncBatchResult>(new ApplySyncBatchCommand
        {
            BatchId = Guid.NewGuid(),
            Operations =
            [
                new SyncFeePaymentOperation
                {
                    ClientOperationId = Guid.NewGuid(),
                    InvoiceId = invoice.Id,
                    Amount = 100m,
                    Method = PaymentMethod.Cash,
                    ReceivedOn = new DateOnly(2026, 4, 10),
                },
            ],
        });

        synced.Results.Single().ReceiptNumber.ShouldBe($"RCP-{code}-202604-000002");
    }

    [Test]
    public async Task ShouldNeverRepeatANumberWhenManyPaymentsAreTakenAtOnce()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Receipt Race", "receipt-race.localhost");
        var (schoolId, campusId) = await ScopeIdsAsync(campus);
        var day = new DateOnly(2026, 4, 10);

        // Each call runs in its own scope and connection, as concurrent requests do.
        var numbers = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
            var sequence = scope.ServiceProvider.GetRequiredService<IReceiptNumberSequence>();
            return await sequence.NextAsync(schoolId, campusId, day, CancellationToken.None);
        }));

        var code = await CampusCodeAsync(campus);
        var expected = Enumerable.Range(1, 20).Select(i => $"RCP-{code}-202604-{i:000000}").Order();
        numbers.Order().ShouldBe(expected);
    }

    private static async Task<string> CampusCodeAsync(Guid campus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.PublicId == campus).Select(c => c.Code).SingleAsync();
    }

    private static async Task<(int SchoolId, int CampusId)> ScopeIdsAsync(Guid campus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var row = await context.Campuses.Where(c => c.PublicId == campus).Select(c => new { c.SchoolId, c.Id }).SingleAsync();
        return (row.SchoolId, row.Id);
    }
}
