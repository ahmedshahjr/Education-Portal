using EducationPortal.Application.Modules.Commands.UpdateModule;
using EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.UpdateLedgerAccount;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The chart of accounts (EDP-44): the standard chart is seeded once, the tree keeps its tiers, types and unique numbers,
/// system control accounts cannot be deactivated, and another school or a school without the Accounting module sees none
/// of it (AGENTS.md sections 2 and 5).
/// </summary>
public class LedgerAccountTests : TestBase
{
    [Test]
    public async Task ShouldSeedTheStandardChartOnceAndMarkPostingLeaves()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger One", "ledger-one.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand())).ShouldBe(ChartOfAccountsDefaults.All.Count);
        (await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand())).ShouldBe(0);

        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        accounts.Count.ShouldBe(ChartOfAccountsDefaults.All.Count);

        var cash = accounts.Single(a => a.Code == "1101");
        cash.IsSystemControl.ShouldBeTrue();
        cash.IsPostingLeaf.ShouldBeTrue();
        cash.Tier.ShouldBe(3);
        accounts.Single(a => a.Code == "1100").IsPostingLeaf.ShouldBeFalse();
        accounts.Single(a => a.Code == "1000").Tier.ShouldBe(1);
        accounts.Single(a => a.Code == "1101").ParentId.ShouldBe(accounts.Single(a => a.Code == "1100").Id);
    }

    [Test]
    public async Task ShouldKeepTheTreeValidAndCodesUnique()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger Tree", "ledger-tree.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand());

        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        var cash = accounts.Single(a => a.Code == "1101");
        var expenses = accounts.Single(a => a.Code == "5101");

        // A sub-account goes one tier down and keeps its parent's type.
        var electricity = await TestApp.SendAsync<Guid>(new CreateLedgerAccountCommand
        {
            ParentId = expenses.Id,
            Code = "5115",
            Name = "Electricity expense",
            Type = AccountType.Expense,
        });
        electricity.ShouldNotBe(Guid.Empty);

        // Duplicate number, wrong type, malformed number and a fifth tier are refused.
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            Code = "1101", Name = "Again", Type = AccountType.Asset,
        }))).Errors.ShouldContainKey("Code");
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            ParentId = expenses.Id, Code = "5199", Name = "Wrong type", Type = AccountType.Income,
        }))).Errors.ShouldContainKey("Type");
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            Code = "12", Name = "Too short", Type = AccountType.Asset,
        }))).Errors.ShouldContainKey("Code");
        var deep = await TestApp.SendAsync<Guid>(new CreateLedgerAccountCommand
        {
            ParentId = cash.Id, Code = "11011", Name = "Petty cash", Type = AccountType.Asset,
        });
        var deepest = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        var pettyCash = deepest.Single(a => a.Id == deep);
        pettyCash.Tier.ShouldBe(4);
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            ParentId = pettyCash.Id, Code = "110111", Name = "Too deep", Type = AccountType.Asset,
        }))).Errors.ShouldContainKey("ParentId");

        // The parent of the new account is no longer a posting leaf.
        deepest.Single(a => a.Code == "1101").IsPostingLeaf.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseABlankAccountNameOnCreateAndRename()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger Blank Name", "ledger-blank-name.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand());
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        var cash = accounts.Single(a => a.Code == "1101");
        var parent = accounts.Single(a => a.Code == "5000");

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            ParentId = parent.Id, Code = "5198", Name = "  ", Type = AccountType.Expense,
        }))).Errors.ShouldContainKey("Name");

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateLedgerAccountCommand
        {
            AccountId = cash.Id, Name = "   ", IsActive = true,
        }))).Errors.ShouldContainKey("Name");
    }

    [Test]
    public async Task ShouldRenameAccountsButNeverDeactivateASystemControlAccount()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger Update", "ledger-update.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand());
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        var cash = accounts.Single(a => a.Code == "1101");

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateLedgerAccountCommand
        {
            AccountId = cash.Id, Name = "Cash", IsActive = false,
        }))).Errors.ShouldContainKey("IsActive");

        await TestApp.SendAsync(new UpdateLedgerAccountCommand { AccountId = cash.Id, Name = "Cash on hand", IsActive = true });
        var renamed = (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).Single(a => a.Code == "1101");
        renamed.Name.ShouldBe("Cash on hand");
        renamed.IsActive.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldKeepAccountsWithPostingsAsActiveLeaves()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger Posted", "ledger-posted.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand());
        var expenses = (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).Single(a => a.Code == "5101");
        var spent = await TestApp.SendAsync<Guid>(new CreateLedgerAccountCommand
        {
            ParentId = expenses.Id, Code = "5116", Name = "Water", Type = AccountType.Expense,
        });
        var cash = (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).Single(a => a.Code == "1101");
        await PostAsync(school.Id, spent, cash.Id);

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateLedgerAccountCommand
        {
            ParentId = spent, Code = "51161", Name = "Bottled", Type = AccountType.Expense,
        }))).Errors.ShouldContainKey("ParentId");
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateLedgerAccountCommand
        {
            AccountId = spent, Name = "Water", IsActive = false,
        }))).Errors.ShouldContainKey("IsActive");

        // A rename stays possible.
        await TestApp.SendAsync(new UpdateLedgerAccountCommand { AccountId = spent, Name = "Water bills", IsActive = true });
    }

    private static async Task PostAsync(int schoolId, Guid debitAccount, Guid creditAccount)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        var debit = await context.LedgerAccounts.SingleAsync(a => a.PublicId == debitAccount);
        var credit = await context.LedgerAccounts.SingleAsync(a => a.PublicId == creditAccount);
        context.JournalEntries.Add(JournalEntry.Post(
            schoolId, campus.Id, VoucherType.Journal, "JV-2026-0001", new DateOnly(2026, 1, 15), "Water", JournalSource.Manual,
            [(debit.Id, 100m, 0m), (credit.Id, 0m, 100m)]));
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldHideTheChartFromAnotherSchoolAndRefuseASchoolWithoutTheModule()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Ledger Hidden One", "ledger-hidden-one.localhost");
        var two = await TestApp.AddSchoolAsync("Ledger Hidden Two", "ledger-hidden-two.localhost");
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Accounting]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Accounting]);

        TestApp.UseTenant(one.Id);
        await TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand());
        var oneAccount = (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).First();

        TestApp.UseTenant(two.Id);
        (await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new UpdateLedgerAccountCommand
        {
            AccountId = oneAccount.Id, Name = "Stolen", IsActive = true,
        }));

        // Accounting is a Core module, so every school has it and no school can switch it off for itself. The master switches the
        // module off for every school (the catalogue's Active switch), and it is refused everywhere until the master switches it on.
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = false });
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new GetLedgerAccountsQuery()));
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = true });
        TestApp.UseTenant(two.Id);
        await TestApp.SendAsync(new GetLedgerAccountsQuery());
    }

    [Test]
    public async Task ShouldRefuseAWriteWithoutTheCreateRight()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Ledger Rights", "ledger-rights.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@ledger-rights.local", TestApp.AdministratorPassword, []);
        await GiveViewOnlyRightAsync(school.Id, userId);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new EnsureDefaultChartOfAccountsCommand()));
    }

    private static async Task GiveViewOnlyRightAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Clerk");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Accounting);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }
}
