using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Application.Sync.Queries.GetSyncConflicts;
using EducationPortal.Domain.Constants;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

/// <summary>The conflict inbox of a campus (EDP-22): the list, its module and campus denials, and the validator.</summary>
public class GetSyncConflictsTests : TestBase
{
    [Test]
    public async Task ShouldListTheDualPaymentConflictsOfACampus()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Inbox List", "inbox-list.localhost");
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await CollectFeePaymentTests.AdmitAsync("Lina", "Haq", "+15555550901", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(new CollectFeePaymentCommand
        {
            InvoiceId = invoice.Id,
            Amount = 1000m,
            Method = PaymentMethod.BankTransfer,
            ReceivedOn = new DateOnly(2026, 4, 10),
            IdempotencyKey = Guid.NewGuid(),
        });
        var applied = await TestApp.SendAsync<ApplySyncBatchResult>(Batch(Operation(invoice.Id, 300m)));
        var conflictId = applied.Results.Single().ConflictId;

        var conflicts = await TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus });

        var conflict = conflicts.Single();
        conflict.ConflictId.ShouldBe(conflictId!.Value);
        conflict.FeeInvoiceId.ShouldBe(invoice.Id);
        conflict.ExcessAmount.ShouldBe(300m);
        conflict.ReceiptNumber.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldListNothingWhenTheCampusHasNoConflicts()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Inbox Empty", "inbox-empty.localhost");

        var conflicts = await TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus });

        conflicts.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAUserWithNoOfflineSyncRight()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Inbox No Right", "inbox-no-right.localhost");
        await TestApp.RunAsUserAsync(school.Id, "viewer@inbox-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Inbox Campus", "inbox-campus.localhost");

        var userId = await TestApp.RunAsUserAsync(school.Id, "inbox@inbox-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveOfflineSyncViewWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseWhenTheOfflineSyncModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Inbox Module Off", "inbox-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@inbox-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldNotReachACampusOfAnotherSchool()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Inbox Mine", "inbox-mine.localhost");
        var other = await TestApp.AddSchoolAsync("Inbox Other", "inbox-other.localhost");
        // The other school has the module, so the request reaches the campus check rather than the module check.
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.OfflineSync]);
        TestApp.UseTenant(other.Id);

        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus }));
    }

    [Test]
    public void ShouldRequireACampus()
    {
        var validator = new GetSyncConflictsQueryValidator();

        validator.Validate(new GetSyncConflictsQuery { CampusId = Guid.Empty }).IsValid.ShouldBeFalse();
        validator.Validate(new GetSyncConflictsQuery { CampusId = Guid.NewGuid() }).IsValid.ShouldBeTrue();
    }

    private static ApplySyncBatchCommand Batch(params SyncFeePaymentOperation[] operations) => new()
    {
        BatchId = Guid.NewGuid(),
        Operations = operations,
    };

    private static SyncFeePaymentOperation Operation(Guid invoiceId, decimal amount) => new()
    {
        ClientOperationId = Guid.NewGuid(),
        InvoiceId = invoiceId,
        Amount = amount,
        Method = PaymentMethod.Cash,
        ReceivedOn = new DateOnly(2026, 4, 10),
        Reference = null,
    };

    /// <summary>A role with the View right on OfflineSync for every campus, but the person is assigned to no campus.</summary>
    private static async Task GiveOfflineSyncViewWithoutCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EducationPortal.Infrastructure.Identity.ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Offline sync viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.OfflineSync);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Viewer", null, "Sync", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }
}
