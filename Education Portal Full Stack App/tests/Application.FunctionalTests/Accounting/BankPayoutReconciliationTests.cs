using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Commands.RecordBankPayout;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Accounting.Queries.GetPayoutReconciliation;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// Bank and gateway payout reconciliation (EDP-47): the payouts booked out of clearing account 1102 must equal the payouts
/// recorded from the statements, so the drift is zero. A reference is recorded once per school, and another school's payouts
/// and a user without the right are refused or hidden.
/// </summary>
public class BankPayoutReconciliationTests : TestBase
{
    private static readonly DateOnly Day = new(2026, 12, 10);

    [Test]
    public async Task ShouldReconcileToZeroWhenEveryBookedPayoutIsRecorded()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Payout Match", "payout-match.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        await PostPayoutVoucherAsync(campus, accounts, 300m);

        await TestApp.SendAsync<Guid>(new RecordBankPayoutCommand { CampusId = campus, Reference = "GW-0001", PaidOn = Day, Amount = 300m });

        var reconciliation = await TestApp.SendAsync<PayoutReconciliationDto>(new GetPayoutReconciliationQuery { AsAt = Day });
        reconciliation.BookedPayouts.ShouldBe(300m);
        reconciliation.RecordedPayouts.ShouldBe(300m);
        reconciliation.Drift.ShouldBe(0m);
        reconciliation.Reconciled.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRefuseAPayoutInALockedReconciliationPeriod()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Payout Lock", "payout-lock.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting, ModuleCode.DataLocks]);
        TestApp.UseTenant(school.Id);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.AccountingReconciliation, CutoffDate = Day });

        await Should.ThrowAsync<DataLockViolationException>(() =>
            TestApp.SendAsync<Guid>(new RecordBankPayoutCommand { CampusId = campus, Reference = "GW-LOCK", PaidOn = Day, Amount = 10m }));
    }

    [Test]
    public async Task ShouldShowTheDriftUntilEveryPayoutIsRecorded()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Payout Drift", "payout-drift.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        await PostPayoutVoucherAsync(campus, accounts, 300m);

        var before = await TestApp.SendAsync<PayoutReconciliationDto>(new GetPayoutReconciliationQuery { AsAt = Day });
        before.Drift.ShouldBe(300m);
        before.Reconciled.ShouldBeFalse();

        await TestApp.SendAsync<Guid>(new RecordBankPayoutCommand { CampusId = campus, Reference = "BANK-7", PaidOn = Day, Amount = 200m });

        var after = await TestApp.SendAsync<PayoutReconciliationDto>(new GetPayoutReconciliationQuery { AsAt = Day });
        after.Drift.ShouldBe(100m);
        after.Reconciled.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseAReferenceAlreadyRecordedInTheSchool()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Payout Duplicate", "payout-duplicate.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.SendAsync<Guid>(new RecordBankPayoutCommand { CampusId = campus, Reference = "DUP-1", PaidOn = Day, Amount = 50m });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RecordBankPayoutCommand
        {
            CampusId = campus, Reference = "DUP-1", PaidOn = Day, Amount = 50m,
        }));
    }

    [Test]
    public async Task ShouldNotCountAnotherSchoolsPayouts()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Payout Isolation One", "payout-iso-one.localhost");
        var two = await TestApp.AddSchoolAsync("Payout Isolation Two", "payout-iso-two.localhost");
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Accounting]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(two.Id);
        var otherCampus = await MainCampusPublicIdAsync(two.Id);
        await TestApp.SendAsync<Guid>(new RecordBankPayoutCommand { CampusId = otherCampus, Reference = "OTHER-1", PaidOn = Day, Amount = 900m });

        TestApp.UseTenant(one.Id);
        var reconciliation = await TestApp.SendAsync<PayoutReconciliationDto>(new GetPayoutReconciliationQuery { AsAt = Day });
        reconciliation.RecordedPayouts.ShouldBe(0m);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new RecordBankPayoutCommand
        {
            CampusId = otherCampus, Reference = "OTHER-2", PaidOn = Day, Amount = 10m,
        }));
    }

    [Test]
    public async Task ShouldRefuseAPayoutFromAUserWithoutTheCreateRight()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Payout Rights", "payout-rights.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "viewer@payout-rights.local", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(new RecordBankPayoutCommand
        {
            CampusId = campus, Reference = "NOPE-1", PaidOn = Day, Amount = 10m,
        }));
    }

    private static async Task PostPayoutVoucherAsync(Guid campus, Dictionary<string, Guid> accounts, decimal amount)
    {
        await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = Day,
            Narration = "Gateway payout",
            Lines = [new JournalLineInput(accounts["1101"], amount, 0), new JournalLineInput(accounts["1102"], 0, amount)],
        });
    }

    private static async Task<Dictionary<string, Guid>> AccountsByCodeAsync()
    {
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        return accounts.ToDictionary(a => a.Code, a => a.Id);
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
