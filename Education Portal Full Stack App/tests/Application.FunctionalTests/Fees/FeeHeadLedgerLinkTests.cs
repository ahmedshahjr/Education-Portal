using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.UpdateLedgerAccount;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Accounting.Queries.GetLedgerAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.UpdateFeeHead;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeHeads;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// The ledger account a fee head posts to (EDP-39, Linked GL Account): a fee head links to an active posting account of its
/// school, an inactive account is refused, and an account that is not the school's is not found (SEC-AUTHZ-03).
/// </summary>
public class FeeHeadLedgerLinkTests : TestBase
{
    [Test]
    public async Task ShouldLinkAFeeHeadToAnActivePostingAccountAndListItsCode()
    {
        await FeeHeadTests.SetUpSchoolAsync("Head Link", "head-link.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var account = await PostingAccountAsync();

        var id = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand
        {
            Code = "TUITION",
            Name = "Tuition",
            TaxClassification = FeeTaxClassification.Exempt,
            LedgerAccountId = account.Id,
        });

        var head = (await TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery())).Single(h => h.Id == id);
        head.LedgerAccountId.ShouldBe(account.Id);
        head.LedgerAccountCode.ShouldBe(account.Code);
    }

    [Test]
    public async Task ShouldClearTheLinkWhenTheAccountIsLeftEmpty()
    {
        await FeeHeadTests.SetUpSchoolAsync("Head Unlink", "head-unlink.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var account = await PostingAccountAsync();
        var id = await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand
        {
            Code = "LAB",
            Name = "Lab",
            TaxClassification = FeeTaxClassification.Exempt,
            LedgerAccountId = account.Id,
        });

        await TestApp.SendAsync(new UpdateFeeHeadCommand { FeeHeadId = id, Name = "Lab", TaxClassification = FeeTaxClassification.Exempt, IsActive = true, LedgerAccountId = null });

        var head = (await TestApp.SendAsync<IReadOnlyList<FeeHeadDto>>(new GetFeeHeadsQuery())).Single(h => h.Id == id);
        head.LedgerAccountId.ShouldBeNull();
        head.LedgerAccountCode.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnInactiveLedgerAccount()
    {
        await FeeHeadTests.SetUpSchoolAsync("Head Inactive Account", "head-inactive-account.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        var account = await PostingAccountAsync();
        await TestApp.SendAsync(new UpdateLedgerAccountCommand { AccountId = account.Id, Name = account.Name, IsActive = false });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new CreateFeeHeadCommand
        {
            Code = "UNIFORM",
            Name = "Uniform",
            TaxClassification = FeeTaxClassification.StandardRated,
            LedgerAccountId = account.Id,
        }));
    }

    [Test]
    public async Task ShouldNotFindAnAccountThatIsNotTheSchools()
    {
        await FeeHeadTests.SetUpSchoolAsync("Head Foreign Account", "head-foreign-account.localhost");

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new CreateFeeHeadCommand
        {
            Code = "HOSTEL",
            Name = "Hostel",
            TaxClassification = FeeTaxClassification.Exempt,
            LedgerAccountId = Guid.NewGuid(),
        }));
    }

    private static async Task<LedgerAccountDto> PostingAccountAsync()
    {
        var accounts = await TestApp.SendAsync<IReadOnlyList<LedgerAccountDto>>(new GetLedgerAccountsQuery());
        return accounts.First(a => a.IsPostingLeaf && a.IsActive && !a.IsSystemControl);
    }
}
