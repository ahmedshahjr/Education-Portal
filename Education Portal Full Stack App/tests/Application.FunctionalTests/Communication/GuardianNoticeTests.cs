using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The guardian notices of EDP-13: a fee invoice and a payment receipt queue one in-app message to each guardian account whose
/// financial notices are on, a repeated billing run queues nothing again, and a guardian who opted out gets none.
/// </summary>
public class GuardianNoticeTests : TestBase
{
    [Test]
    public async Task ShouldQueueOneFeeInvoiceNoticeForAGuardianWithFinancialNoticesAndNotTwice()
    {
        var (school, campus, guardianAccount) = await SetUpWithGuardianAsync("Notice Invoice", "notice-invoice.localhost", financial: true);

        var first = await BillOneInvoiceAsync(campus);
        first.Created.ShouldBe(1);
        (await OutboxForAsync(school.Id, guardianAccount, "fee-invoice:")).Count.ShouldBe(1);

        var second = await BillOneInvoiceAsync(campus);
        second.Created.ShouldBe(0);
        (await OutboxForAsync(school.Id, guardianAccount, "fee-invoice:")).Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldQueueAFeeInvoiceNoticeToNoGuardianWhoOptedOutOfFinancialNotices()
    {
        var (school, campus, guardianAccount) = await SetUpWithGuardianAsync("Notice Opt Out", "notice-opt-out.localhost", financial: false);

        await BillOneInvoiceAsync(campus);

        (await OutboxForAsync(school.Id, guardianAccount, "fee-invoice:")).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldQueueAReceiptNoticeWhenAPaymentIsCollected()
    {
        var (school, campus, guardianAccount) = await SetUpWithGuardianAsync("Notice Receipt", "notice-receipt.localhost", financial: true);
        (await BillOneInvoiceAsync(campus)).Created.ShouldBe(1);
        var invoiceId = await FirstInvoiceIdAsync(school.Id);

        var receipt = await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoiceId, 400m));

        var notices = await OutboxForAsync(school.Id, guardianAccount, "fee-receipt:");
        notices.Count.ShouldBe(1);
        notices[0].SourceKey.ShouldContain(receipt.Number);
    }

    /// <summary>Creates a school with one admitted student and a linked guardian who has an account, then runs as the administrator.</summary>
    private static async Task<(EntityIds School, Guid Campus, string GuardianAccount)> SetUpWithGuardianAsync(string name, string domain, bool financial)
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync(name, domain);
        var administratorId = await AdministratorIdAsync(school.Id, domain);
        var student = await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550801", "Class 1", campus);

        var guardian = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent, Phone = "+15555550802" });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = guardian, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = guardian,
            StudentId = student,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = financial,
        });
        var guardianAccount = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "hina", guardian);
        TestApp.RunAsExistingUser(school.Id, administratorId, [Roles.Administrator]);

        return (school, campus, guardianAccount);
    }

    private static async Task<string> AdministratorIdAsync(int schoolId, string domain)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return (await userManager.FindByNameAsync($"admin@{domain}"))!.Id;
    }

    private static async Task<BillFeesResult> BillOneInvoiceAsync(Guid campus) =>
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

    private static async Task<Guid> FirstInvoiceIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeeInvoices.Select(i => i.PublicId).SingleAsync();
    }

    /// <summary>The in-app outbox messages of one recipient account whose source key starts with <paramref name="sourceKeyPrefix"/>.</summary>
    private static async Task<List<OutboxMessage>> OutboxForAsync(int schoolId, string account, string sourceKeyPrefix)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages
            .Where(m => m.RecipientAccountId == account && m.Channel == OutboxChannel.InApp && m.SourceKey.StartsWith(sourceKeyPrefix))
            .ToListAsync();
    }
}
