using EducationPortal.Application.Accounting.Commands.ApproveJournalVoucher;
using EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostJournalVoucher;
using EducationPortal.Application.Accounting.Commands.ReverseJournalVoucher;
using EducationPortal.Application.Accounting.Commands.UploadVoucherAttachment;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetJournalVoucher;
using EducationPortal.Application.Accounting.Queries.GetJournalVouchers;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Accounting.Queries.GetVoucherAttachmentFile;
using EducationPortal.Application.Accounting.Queries.GetVoucherAttachments;
using EducationPortal.Application.Campuses.Commands.DeleteCampus;
using EducationPortal.Application.Modules.Commands.UpdateModule;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// Manual journal vouchers (EDP-45): a voucher posts only when it balances, on active posting accounts, with a campus and an
/// open period. A posted voucher is corrected only by a reversal, which another person with the Approve right posts.
/// Other schools and schools without the module see none of it.
/// </summary>
public class JournalVoucherTests : TestBase
{
    private static readonly DateOnly VoucherDate = new(2026, 12, 10);

    [Test]
    public async Task ShouldPostABalancedVoucherAndNumberItByTypeAndYear()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal One", "journal-one.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        var first = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Electricity for November",
            Lines = [Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 500)],
        });

        var list = await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery());
        var voucher = list.Single();
        voucher.Id.ShouldBe(first);
        voucher.Number.ShouldBe("JV-2026-0001");
        voucher.Amount.ShouldBe(500m);
        voucher.Status.ShouldBe(JournalStatus.Posted);

        var detail = await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = first });
        detail.Lines.Count.ShouldBe(2);
        detail.Lines.Sum(l => l.Debit).ShouldBe(detail.Lines.Sum(l => l.Credit));
        detail.Lines.Single(l => l.AccountCode == "5101").Debit.ShouldBe(500m);
    }

    [Test]
    public async Task ShouldListOnlyTheVouchersOfTheCampusAskedFor()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Campus", "journal-campus.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        var voucher = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Electricity",
            Lines = [Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 500)],
        });

        var ofCampus = await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery { CampusId = campus });
        ofCampus.Single().Id.ShouldBe(voucher);

        var ofUnknownCampus = await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery { CampusId = Guid.NewGuid() });
        ofUnknownCampus.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldShowTheNetBalanceOfEachAccountFromTheVouchersPosted()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Balances", "journal-balances.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Electricity for November",
            Lines = [Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 500)],
        });

        var rows = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        rows.Single(a => a.Code == "5101").Balance.ShouldBe(500m);
        rows.Single(a => a.Code == "1101").Balance.ShouldBe(-500m);
        rows.Single(a => a.Code == "4101").Balance.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldRefuseAVoucherThatDoesNotBalanceOrPostsToTheWrongAccount()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Refusals", "journal-refusals.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        await AssertRefusedAsync(campus, [Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 400)]);
        await AssertRefusedAsync(campus, [Line(accounts["5101"], debit: 500), Line(accounts["1101"], debit: 500)]);
        await AssertRefusedAsync(campus, [Line(accounts["5101"], debit: 500, credit: 500), Line(accounts["1101"], credit: 0)]);
        await AssertRefusedAsync(campus, [Line(accounts["5101"], debit: 500)]);
        await AssertRefusedAsync(campus, [Line(accounts["1100"], debit: 500), Line(accounts["1101"], credit: 500)]); // a group, not a leaf

        // An inactive account takes no entry.
        await TestApp.SendAsync(new CreateLedgerAccountCommand { ParentId = accounts["5000"], Code = "5199", Name = "Old fees", Type = AccountType.Expense });
        var old = (await AccountsByCodeAsync())["5199"];
        await TestApp.SendAsync(new EducationPortal.Application.Accounting.Commands.UpdateLedgerAccount.UpdateLedgerAccountCommand { AccountId = old, Name = "Old fees", IsActive = false });
        await AssertRefusedAsync(campus, [Line(old, debit: 500), Line(accounts["1101"], credit: 500)]);
    }

    [Test]
    public async Task ShouldReverseOnceWithAnotherPersonsApproval()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Reverse", "journal-reverse.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        var original = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Wrong amount",
            Lines = [Line(accounts["5101"], debit: 300), Line(accounts["1101"], credit: 300)],
        });

        // The poster cannot approve the reversal of their own voucher.
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand
        {
            VoucherId = original, Reason = "Typing error",
        }));

        // Another person with the Approve right can.
        var approverId = await TestApp.RunAsUserAsync(school.Id, "approver@journal-reverse.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school.Id, approverId, approve: true);
        TestApp.UseTenant(school.Id);
        var reversal = await TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand { VoucherId = original, Reason = "Typing error" });

        var detail = await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = reversal });
        detail.Voucher.ReversesId.ShouldBe(original);
        detail.Lines.Single(l => l.AccountCode == "5101").Credit.ShouldBe(300m);
        detail.Lines.Single(l => l.AccountCode == "1101").Debit.ShouldBe(300m);
        detail.Audit.ReversalReason.ShouldBe("Typing error");
        detail.Audit.PostedAt.ShouldBeGreaterThan(DateTimeOffset.MinValue);
        var originalDetail = await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = original });
        originalDetail.Voucher.Status.ShouldBe(JournalStatus.Reversed);
        originalDetail.Audit.ReversedByVoucherId.ShouldBe(reversal);
        originalDetail.Audit.ReversedByNumber.ShouldBe(detail.Voucher.Number);
        originalDetail.Audit.ReversalReason.ShouldBeNull();

        // A posted voucher is reversed once only.
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand
        {
            VoucherId = original, Reason = "Again",
        }))).Errors.ShouldContainKey("VoucherId");
    }

    [Test]
    public async Task ShouldRefuseAPostingInAClosedPeriod()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Locked", "journal-locked.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        await TestApp.SendAsync(new SetPeriodCutoffCommand
        {
            CampusId = campus,
            Section = DataLockSection.AccountingVouchers,
            CutoffDate = new DateOnly(2026, 12, 5),
        });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = new DateOnly(2026, 12, 3),
            Narration = "Backdated",
            Lines = [Line(accounts["5101"], debit: 100), Line(accounts["1101"], credit: 100)],
        }));
    }

    [Test]
    public async Task ShouldHideVouchersFromAnotherSchoolAndRefuseASchoolWithoutTheModule()
    {
        await TestApp.RunAsAdministratorAsync();
        var one = await TestApp.AddSchoolAsync("Journal Hidden One", "journal-hidden-one.localhost");
        var two = await TestApp.AddSchoolAsync("Journal Hidden Two", "journal-hidden-two.localhost");
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Accounting]);
        await TestApp.SubscribeAsync(two.Id, [ModuleCode.Accounting]);

        TestApp.UseTenant(one.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(one.Id);
        var accounts = await AccountsByCodeAsync();
        var voucher = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Private",
            Lines = [Line(accounts["5101"], debit: 50), Line(accounts["1101"], credit: 50)],
        });

        TestApp.UseTenant(two.Id);
        (await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetJournalVoucherQuery { VoucherId = voucher }));

        // Accounting is a Core module, so every school has it and no school can switch it off for itself. The master switches the
        // module off for every school (the catalogue's Active switch), and it is refused everywhere until the master switches it on.
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = false });
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new GetJournalVouchersQuery()));
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(new UpdateModuleCommand { Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.", IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = true });
        TestApp.UseTenant(two.Id);
        await TestApp.SendAsync(new GetJournalVouchersQuery());
    }

    [Test]
    public async Task ShouldRefuseAPostingWithoutTheCreateRight()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Rights", "journal-rights.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        var viewerId = await TestApp.RunAsUserAsync(school.Id, "viewer@journal-rights.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school.Id, viewerId, approve: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Not allowed",
            Lines = [Line(accounts["5101"], debit: 10), Line(accounts["1101"], credit: 10)],
        }));
    }

    [Test]
    public async Task ShouldRefuseABlankNarrationBlankReversalReasonAndAnUnsetEntryDate()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Blanks", "journal-blanks.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        var lines = new[] { Line(accounts["5101"], debit: 500), Line(accounts["1101"], credit: 500) };

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus, Type = VoucherType.Journal, EntryDate = VoucherDate, Narration = "   ", Lines = lines,
        }))).Errors.ShouldContainKey("Narration");

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus, Type = VoucherType.Journal, EntryDate = default, Narration = "Fees", Lines = lines,
        }))).Errors.ShouldContainKey("EntryDate");

        var posted = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus, Type = VoucherType.Journal, EntryDate = VoucherDate, Narration = "Fees", Lines = lines,
        });
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand
        {
            VoucherId = posted, Reason = "   ",
        }))).Errors.ShouldContainKey("Reason");
    }

    [Test]
    public async Task ShouldLetOnlyOneOfTwoConcurrentReversalsThrough()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Race Reverse", "journal-race-reverse.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();
        var original = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Wrong amount",
            Lines = [Line(accounts["5101"], debit: 300), Line(accounts["1101"], credit: 300)],
        });
        var approverId = await TestApp.RunAsUserAsync(school.Id, "approver@journal-race-reverse.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school.Id, approverId, approve: true);
        TestApp.UseTenant(school.Id);

        // Two reversals of the same voucher at the same time: exactly one may succeed, the other is refused cleanly.
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            try
            {
                await TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand { VoucherId = original, Reason = "Typing error" });
                return (Exception?)null;
            }
            catch (Exception error)
            {
                return error;
            }
        }));

        outcomes.Count(o => o is null).ShouldBe(1);
        outcomes.Count(o => o is ValidationException).ShouldBe(1);
        (await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = original })).Audit.ReversedByVoucherId.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldGiveTwoConcurrentPostingsDifferentNumbers()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Race Post", "journal-race-post.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var campus = await MainCampusPublicIdAsync(school.Id);
        var accounts = await AccountsByCodeAsync();

        // Two postings take the next number at the same time: each must end with its own number, never a database error.
        var ids = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Fees",
            Lines = [Line(accounts["5101"], debit: 100), Line(accounts["1101"], credit: 100)],
        })));

        var numbers = new List<string>();
        foreach (var id in ids)
        {
            numbers.Add((await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = id })).Voucher.Number);
        }

        numbers.Distinct().Count().ShouldBe(2);
    }

    [Test]
    public async Task ShouldStillListAndShowTheVouchersOfADeletedCampus()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Journal Closed Campus", "journal-closed.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var added = Campus.Create(school.Id, "North", "0002");
        await TestApp.AddAsync(added);
        var accounts = await AccountsByCodeAsync();
        var voucher = await TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = added.PublicId,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Closing bill",
            Lines = [Line(accounts["5101"], debit: 100), Line(accounts["1101"], credit: 100)],
        });
        await TestApp.SendAsync(new DeleteCampusCommand { CampusId = added.PublicId });

        var list = await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery());
        var detail = await TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = voucher });

        list.Single().CampusId.ShouldBe(Guid.Empty);
        detail.Voucher.CampusId.ShouldBe(Guid.Empty);
    }

    [Test]
    public async Task ShouldApproveOnceByAnotherPersonAndRefuseThePoster()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Approve", "journal-approve.localhost");
        var voucher = await PostAsync(campus, accounts);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher }));
        (await DetailAsync(voucher)).Audit.PostedByMe.ShouldBeTrue();

        var approverId = await TestApp.RunAsUserAsync(school, "approver@journal-approve.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school, approverId, approve: true);
        TestApp.UseTenant(school);
        await TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher });

        var detail = await DetailAsync(voucher);
        detail.Voucher.ApprovedAt.ShouldNotBeNull();
        detail.Voucher.Status.ShouldBe(JournalStatus.Posted);
        detail.Audit.PostedByMe.ShouldBeFalse();
        (await TestApp.SendAsync<IReadOnlyList<JournalVoucherDto>>(new GetJournalVouchersQuery())).Single().ApprovedAt.ShouldNotBeNull();

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher })))
            .Errors.ShouldContainKey("VoucherId");
    }

    [Test]
    public async Task ShouldRefuseApprovingAReversedVoucher()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Approve Reversed", "journal-approve-reversed.localhost");
        var voucher = await PostAsync(campus, accounts);
        var approverId = await TestApp.RunAsUserAsync(school, "approver@journal-approve-reversed.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school, approverId, approve: true);
        TestApp.UseTenant(school);
        await TestApp.SendAsync<Guid>(new ReverseJournalVoucherCommand { VoucherId = voucher, Reason = "Typing error" });

        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher })))
            .Errors.ShouldContainKey("VoucherId");
    }

    [Test]
    public async Task ShouldRefuseApprovalWithoutTheRightOrOnAnotherCampus()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Approve Rights", "journal-approve-rights.localhost");
        var north = Campus.Create(school, "North", "0002");
        await TestApp.AddAsync(north);
        var atMain = await PostAsync(campus, accounts);
        var atNorth = await PostAsync(north.PublicId, accounts);

        var viewerId = await TestApp.RunAsUserAsync(school, "viewer@journal-approve-rights.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school, viewerId, approve: false);
        TestApp.UseTenant(school);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = atMain }));

        // An approver assigned to the main campus only cannot approve a voucher of another campus.
        var approverId = await TestApp.RunAsUserAsync(school, "approver@journal-approve-rights.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school, approverId, approve: true);
        TestApp.UseTenant(school);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = atNorth }));
    }

    [Test]
    public async Task ShouldRefuseApprovalFromAnotherSchoolAndWhenTheModuleIsOff()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Approve One", "journal-approve-one.localhost");
        var voucher = await PostAsync(campus, accounts);

        await TestApp.RunAsAdministratorAsync();
        var other = await TestApp.AddSchoolAsync("Journal Approve Two", "journal-approve-two.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher }));

        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(AccountingModule(active: false));
        TestApp.UseTenant(school);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new ApproveJournalVoucherCommand { VoucherId = voucher }));
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(AccountingModule(active: true));
    }

    [Test]
    public async Task ShouldAttachListAndDownloadADocument()
    {
        var (_, campus, accounts) = await ArrangeSchoolAsync("Journal Attach", "journal-attach.localhost");
        var voucher = await PostAsync(campus, accounts);
        var other = await PostAsync(campus, accounts);

        await TestApp.SendAsync(Upload(voucher, Pdf(), "bill.pdf"));

        var file = (await AttachmentsAsync(voucher)).Single();
        file.FileName.ShouldBe("bill.pdf");
        file.ContentType.ShouldBe("application/pdf");
        var downloaded = await TestApp.SendAsync<VoucherAttachmentFileDto>(new GetVoucherAttachmentFileQuery { VoucherId = voucher, AttachmentId = file.Id });
        downloaded.Content.ShouldBe(Pdf());

        // An attachment belongs to its voucher only.
        (await AttachmentsAsync(other)).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetVoucherAttachmentFileQuery { VoucherId = other, AttachmentId = file.Id }));
    }

    [Test]
    public async Task ShouldRefuseAWrongInfectedOrOversizedFileAndASixthOne()
    {
        var (_, campus, accounts) = await ArrangeSchoolAsync("Journal Attach Refused", "journal-attach-refused.localhost");
        var voucher = await PostAsync(campus, accounts);

        await AssertUploadRefusedAsync(voucher, "plain text"u8.ToArray());
        await AssertUploadRefusedAsync(voucher, []);
        await AssertUploadRefusedAsync(voucher, Pdf(HomeworkFileScannerFake.EicarTestString));
        await AssertUploadRefusedAsync(voucher, [.. Pdf(), .. new byte[HomeworkFileRules.MaxBytes]]);

        for (var i = 0; i < JournalEntryAttachment.MaxPerVoucher; i++)
        {
            await TestApp.SendAsync(Upload(voucher, Pdf(), $"bill-{i}.pdf"));
        }

        await AssertUploadRefusedAsync(voucher, Pdf());
        (await AttachmentsAsync(voucher)).Count.ShouldBe(JournalEntryAttachment.MaxPerVoucher);
    }

    [Test]
    public async Task ShouldRefuseAttachmentsWithoutTheRightOrOnAnotherCampus()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Attach Rights", "journal-attach-rights.localhost");
        var north = Campus.Create(school, "North", "0002");
        await TestApp.AddAsync(north);
        var atMain = await PostAsync(campus, accounts);
        var atNorth = await PostAsync(north.PublicId, accounts);

        var viewerId = await TestApp.RunAsUserAsync(school, "viewer@journal-attach-rights.local", TestApp.AdministratorPassword, []);
        await GiveRightAsync(school, viewerId, approve: false);
        TestApp.UseTenant(school);

        // View lets the user see the attachments of their own campus, but not add one, and nothing of another campus.
        (await AttachmentsAsync(atMain)).ShouldBeEmpty();
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Upload(atMain, Pdf(), "bill.pdf")));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetVoucherAttachmentsQuery { VoucherId = atNorth }));
    }

    [Test]
    public async Task ShouldHideAttachmentsFromAnotherSchoolAndWhenTheModuleIsOff()
    {
        var (school, campus, accounts) = await ArrangeSchoolAsync("Journal Attach One", "journal-attach-one.localhost");
        var voucher = await PostAsync(campus, accounts);
        await TestApp.SendAsync(Upload(voucher, Pdf(), "bill.pdf"));
        var file = (await AttachmentsAsync(voucher)).Single();

        await TestApp.RunAsAdministratorAsync();
        var other = await TestApp.AddSchoolAsync("Journal Attach Two", "journal-attach-two.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetVoucherAttachmentsQuery { VoucherId = voucher }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetVoucherAttachmentFileQuery { VoucherId = voucher, AttachmentId = file.Id }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(Upload(voucher, Pdf(), "other.pdf")));

        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(AccountingModule(active: false));
        TestApp.UseTenant(school);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new GetVoucherAttachmentsQuery { VoucherId = voucher }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(Upload(voucher, Pdf(), "off.pdf")));
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(AccountingModule(active: true));
    }

    private static byte[] Pdf(string text = "bill") => System.Text.Encoding.ASCII.GetBytes("%PDF-1.7\n" + text);

    private static UploadVoucherAttachmentCommand Upload(Guid voucher, byte[] content, string name) =>
        new() { VoucherId = voucher, FileName = name, Content = content };

    private static Task<IReadOnlyList<VoucherAttachmentDto>> AttachmentsAsync(Guid voucher) =>
        TestApp.SendAsync<IReadOnlyList<VoucherAttachmentDto>>(new GetVoucherAttachmentsQuery { VoucherId = voucher });

    private static async Task AssertUploadRefusedAsync(Guid voucher, byte[] content) =>
        (await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Upload(voucher, content, "bill.pdf")))).Errors.ShouldContainKey("Content");

    private static UpdateModuleCommand AccountingModule(bool active) => new()
    {
        Code = ModuleCode.Accounting, Name = "Accounting", Description = "Chart of accounts, journal vouchers, the general ledger and financial statements.",
        IsCore = true, SortOrder = 80, IsDefaultEnabled = true, IsActive = active,
    };

    private static async Task<(int School, Guid Campus, Dictionary<string, Guid> Accounts)> ArrangeSchoolAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        return (school.Id, await MainCampusPublicIdAsync(school.Id), await AccountsByCodeAsync());
    }

    private static Task<Guid> PostAsync(Guid campus, Dictionary<string, Guid> accounts) => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
    {
        CampusId = campus,
        Type = VoucherType.Journal,
        EntryDate = VoucherDate,
        Narration = "Electricity",
        Lines = [Line(accounts["5101"], debit: 100), Line(accounts["1101"], credit: 100)],
    });

    private static Task<JournalVoucherDetailDto> DetailAsync(Guid voucher) =>
        TestApp.SendAsync<JournalVoucherDetailDto>(new GetJournalVoucherQuery { VoucherId = voucher });

    private static JournalLineInput Line(Guid account, decimal debit = 0, decimal credit = 0) => new(account, debit, credit);

    private static async Task AssertRefusedAsync(Guid campus, IReadOnlyList<JournalLineInput> lines)
    {
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new PostJournalVoucherCommand
        {
            CampusId = campus,
            Type = VoucherType.Journal,
            EntryDate = VoucherDate,
            Narration = "Refused",
            Lines = lines,
        }));
    }

    private static async Task<Dictionary<string, Guid>> AccountsByCodeAsync()
    {
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        return accounts.ToDictionary(a => a.Code, a => a.Id);
    }

    private static async Task GiveRightAsync(int schoolId, string userId, bool approve)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, approve ? "Controller" : "Viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Accounting);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: approve, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        // The campus right needs the user to be assigned to the campus as well (ADR-022).
        var person = UserDetails.Create(schoolId, "Journal", null, "Clerk", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
