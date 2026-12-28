using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

/// <summary>The campus-to-cloud sync of offline payments (EDP-69): idempotency, dual-payment conflicts and the denial cases.</summary>
public class ApplySyncBatchTests : TestBase
{
    [Test]
    public async Task ShouldApplyAnOfflinePaymentWithinTheBalance()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Apply", "sync-apply.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);

        var result = await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 400m)));

        var outcome = result.Results.Single();
        outcome.Outcome.ShouldBe(SyncOutcome.Applied);
        outcome.Replayed.ShouldBeFalse();
        outcome.ReceiptNumber.ShouldNotBeNull();
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(400m);
    }

    [Test]
    public async Task ShouldAnswerAReplayedOperationWithoutTakingTheMoneyAgain()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Replay", "sync-replay.localhost");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550802", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);
        var batch = Batch(Operation(invoice.Id, 250m));

        var first = await TestApp.SendAsync<ApplySyncBatchResult>(batch);
        var second = await TestApp.SendAsync<ApplySyncBatchResult>(batch);

        second.Results.Single().Replayed.ShouldBeTrue();
        second.Results.Single().ReceiptId.ShouldBe(first.Results.Single().ReceiptId);
        second.Results.Single().ReceiptNumber.ShouldBe(first.Results.Single().ReceiptNumber);
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(250m);
    }

    [Test]
    public async Task ShouldKeepBothReceiptsAndCreditTheExcessWhenTheInvoiceWasAlreadyPaidOnline()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Dual", "sync-dual.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Lina", "Haq", "+15555550803", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);
        var online = await TestApp.SendAsync<CollectFeePaymentResult>(new CollectFeePaymentCommand
        {
            InvoiceId = invoice.Id,
            Amount = 1000m,
            Method = PaymentMethod.BankTransfer,
            ReceivedOn = new DateOnly(2026, 4, 10),
            IdempotencyKey = Guid.NewGuid(),
        });

        var result = await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 300m)));

        var outcome = result.Results.Single();
        outcome.Outcome.ShouldBe(SyncOutcome.Conflict);
        outcome.ExcessAmount.ShouldBe(300m);
        outcome.ConflictId.ShouldNotBeNull();
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(1000m);
        online.ReceiptId.ShouldNotBe(outcome.ReceiptId!.Value);

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var conflict = await context.DualPaymentConflicts.SingleAsync(c => c.PublicId == outcome.ConflictId);
        conflict.ExcessAmount.ShouldBe(300m);
        var advanceCredit = await context.LedgerAccounts.SingleAsync(a => a.SchoolId == school.Id && a.Code == "2150");
        var credit = await context.JournalLines.SingleAsync(l => l.JournalEntryId == conflict.JournalEntryId && l.LedgerAccountId == advanceCredit.Id);
        credit.Credit.ShouldBe(300m);
    }

    [Test]
    public async Task ShouldRefuseAnOfflinePaymentDatedInAClosedPeriodAndRecordTheReason()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Locked", "sync-locked.localhost");
        await CollectFeePaymentTests.AdmitAsync("Zara", "Noor", "+15555550804", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesCollection, CutoffDate = new DateOnly(2026, 4, 30) });

        var result = await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 100m)));

        var outcome = result.Results.Single();
        outcome.Outcome.ShouldBe(SyncOutcome.Rejected);
        outcome.RejectionCode.ShouldBe(ApplySyncBatchCommandHandler.PeriodLockedCode);
        outcome.ReceiptId.ShouldBeNull();
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldRefuseTheWholeBatchForACampusTheUserCannotAct()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Denied", "sync-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sami", "Rafi", "+15555550805", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@sync-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveFeesCreateWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 100m))));
    }

    [Test]
    public async Task ShouldRefuseTheBatchWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Sync Module Off", "sync-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@sync-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(Guid.NewGuid(), 100m))));
    }

    [Test]
    public async Task ShouldNotReachAnInvoiceOfAnotherSchool()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Mine", "sync-mine.localhost");
        await CollectFeePaymentTests.AdmitAsync("Hana", "Iqbal", "+15555550806", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);

        var otherSchool = await TestApp.AddSchoolAsync("Sync Other", "sync-other.localhost");
        await TestApp.SubscribeAsync(otherSchool.Id, [ModuleCode.Students, ModuleCode.Fees, ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(otherSchool.Id, "admin@sync-other.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(otherSchool.Id);

        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() => TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 100m))));
    }

    [Test]
    public void ShouldRefuseABatchWithARepeatedOperationIdOrNoOperations()
    {
        var validator = new ApplySyncBatchCommandValidator();
        var id = Guid.NewGuid();
        var invoice = Guid.NewGuid();

        validator.Validate(Batch(Operation(invoice, 10m, id), Operation(invoice, 10m, id))).IsValid.ShouldBeFalse();
        validator.Validate(Batch()).IsValid.ShouldBeFalse();
        validator.Validate(Batch(Operation(invoice, 10m, id))).IsValid.ShouldBeTrue();
    }

    private static async Task<FeeInvoiceDto> BillOneInvoiceAsync(Guid campus) => await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

    [Test]
    public async Task ShouldRefuseAReusedOperationIdThatCarriesAnotherPayloadAndChangeNothing()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Reuse", "sync-reuse.localhost");
        await CollectFeePaymentTests.AdmitAsync("Zara", "Ali", "+15555550803", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);
        var clientOperationId = Guid.NewGuid();
        await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 250m, clientOperationId)));

        var replay = await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 300m, clientOperationId)));

        var refused = replay.Results.Single();
        refused.Outcome.ShouldBe(SyncOutcome.Rejected);
        refused.Replayed.ShouldBeTrue();
        refused.RejectionCode.ShouldBe(ApplySyncBatchCommandHandler.ClientOperationReusedCode);
        refused.ReceiptId.ShouldBeNull();
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(250m);
    }

    [Test]
    public async Task ShouldApplyAnOperationOnceWhenTwoPushesOfItArriveAtTheSameTime()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Sync Race", "sync-race.localhost");
        await CollectFeePaymentTests.AdmitAsync("Nadia", "Khan", "+15555550804", "Class 1", campus);
        var invoice = await BillOneInvoiceAsync(campus);
        var operation = Operation(invoice.Id, 200m);

        // Two pushes of the same operation. One may be refused as busy, which the client answers by sending the batch again.
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            try
            {
                return (await TestApp.SendAsync<ApplySyncBatchResult>(Batch(operation))).Results.Single();
            }
            catch (SyncOperationInProgressException)
            {
                return null;
            }
        }));

        // A request that lost the race may also get the stored outcome back as a replay; only a new application counts.
        results.Count(r => r is { Outcome: SyncOutcome.Applied, Replayed: false }).ShouldBe(1);
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).Paid.ShouldBe(200m);
    }

    private static ApplySyncBatchCommand Batch(params SyncFeePaymentOperation[] operations) => new()
    {
        BatchId = Guid.NewGuid(),
        Operations = operations,
    };

    private static SyncFeePaymentOperation Operation(Guid invoiceId, decimal amount, Guid? clientOperationId = null) => new()
    {
        ClientOperationId = clientOperationId ?? Guid.NewGuid(),
        InvoiceId = invoiceId,
        Amount = amount,
        Method = PaymentMethod.Cash,
        ReceivedOn = new DateOnly(2026, 4, 10),
        Reference = null,
    };
}
