using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Fees;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Sync.Commands.ApplySyncBatch;
using EducationPortal.Application.Sync.Commands.ResolveSyncConflict;
using EducationPortal.Application.Sync.Queries.GetSyncConflicts;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Sync;

/// <summary>Resolving a dual-payment conflict (EDP-22): the three resolutions, the once-only rule, the reason, and the denials.</summary>
public class ResolveSyncConflictTests : TestBase
{
    [Test]
    [TestCase(ConflictResolution.KeepCloudVersion)]
    [TestCase(ConflictResolution.KeepCampusVersion)]
    [TestCase(ConflictResolution.MarkResolved)]
    public async Task ShouldRecordEachResolutionOnTheOpenConflict(ConflictResolution resolution)
    {
        var (_, campus, conflictId) = await RaiseConflictAsync($"resolve-{resolution}".ToLowerInvariant());

        await TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = resolution, Reason = "Matched to the bank statement" });

        var conflict = (await TestApp.SendAsync<IReadOnlyList<SyncConflictDto>>(new GetSyncConflictsQuery { CampusId = campus })).Single();
        conflict.Resolution.ShouldBe(resolution);
        conflict.ResolvedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldKeepTheMoneyAsItWasWhenResolving()
    {
        var (_, campus, conflictId) = await RaiseConflictAsync("resolve-money");
        var before = await MoneyAsync(campus);

        await TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.KeepCampusVersion, Reason = "Campus receipt is the one on file" });

        (await MoneyAsync(campus)).ShouldBe(before);
    }

    [Test]
    public async Task ShouldRefuseAConflictThatIsAlreadyResolved()
    {
        var (_, _, conflictId) = await RaiseConflictAsync("resolve-twice");
        await TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.MarkResolved, Reason = "First close" });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.KeepCloudVersion, Reason = "Second close" }));
    }

    [Test]
    public async Task ShouldRefuseAResolutionWithoutAReason()
    {
        var (_, _, conflictId) = await RaiseConflictAsync("resolve-no-reason");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.MarkResolved, Reason = "   " }));
    }

    [Test]
    public async Task ShouldRefuseAConflictOfAnotherSchool()
    {
        var (_, _, conflictId) = await RaiseConflictAsync("resolve-other-school");
        var other = await TestApp.AddSchoolAsync("Resolve Other", "resolve-other.localhost");
        // The other school has the module, so the request reaches the conflict lookup rather than the module check.
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.OfflineSync]);
        TestApp.UseTenant(other.Id);

        await Should.ThrowAsync<Ardalis.GuardClauses.NotFoundException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.MarkResolved, Reason = "Not mine" }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var (school, campus, conflictId) = await RaiseConflictAsync("resolve-campus");
        var userId = await TestApp.RunAsUserAsync(school.Id, "resolver@resolve-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveOfflineSyncRightAsync(school.Id, userId, campus, canApprove: true, assignCampus: false);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.MarkResolved, Reason = "No campus" }));
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheApproveRight()
    {
        var (school, campus, conflictId) = await RaiseConflictAsync("resolve-right");
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@resolve-right.localhost", TestApp.AdministratorPassword, []);
        await GiveOfflineSyncRightAsync(school.Id, userId, campus, canApprove: false, assignCampus: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = conflictId, Resolution = ConflictResolution.MarkResolved, Reason = "View only" }));
    }

    [Test]
    public async Task ShouldRefuseWhenTheOfflineSyncModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Resolve Module Off", "resolve-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@resolve-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new ResolveSyncConflictCommand { ConflictId = Guid.NewGuid(), Resolution = ConflictResolution.MarkResolved, Reason = "Module off" }));
    }

    [Test]
    public void ShouldAcceptAReasonUpToTheLimitAndRefuseOneOver()
    {
        var validator = new ResolveSyncConflictCommandValidator();
        var id = Guid.NewGuid();

        validator.Validate(new ResolveSyncConflictCommand { ConflictId = id, Resolution = ConflictResolution.MarkResolved, Reason = new string('a', DualPaymentConflict.ResolutionReasonMaxLength) }).IsValid.ShouldBeTrue();
        validator.Validate(new ResolveSyncConflictCommand { ConflictId = id, Resolution = ConflictResolution.MarkResolved, Reason = new string('a', DualPaymentConflict.ResolutionReasonMaxLength + 1) }).IsValid.ShouldBeFalse();
    }

    [Test]
    public void ShouldRefuseAMissingConflictOrAnUnknownResolution()
    {
        var validator = new ResolveSyncConflictCommandValidator();

        validator.Validate(new ResolveSyncConflictCommand { ConflictId = Guid.Empty, Resolution = ConflictResolution.MarkResolved, Reason = "x" }).IsValid.ShouldBeFalse();
        validator.Validate(new ResolveSyncConflictCommand { ConflictId = Guid.NewGuid(), Resolution = (ConflictResolution)99, Reason = "x" }).IsValid.ShouldBeFalse();
    }

    /// <summary>A school with a campus, an invoice paid in part online and a counter payment taken offline above the balance.</summary>
    private static async Task<(EntityIds School, Guid Campus, Guid ConflictId)> RaiseConflictAsync(string name)
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync(name, $"{name}.localhost");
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
        var applied = await TestApp.SendAsync<ApplySyncBatchResult>(new ApplySyncBatchCommand
        {
            BatchId = Guid.NewGuid(),
            Operations = [new SyncFeePaymentOperation
            {
                ClientOperationId = Guid.NewGuid(),
                InvoiceId = invoice.Id,
                Amount = 300m,
                Method = PaymentMethod.Cash,
                ReceivedOn = new DateOnly(2026, 4, 10),
            }],
        });

        return (school, campus, applied.Results.Single().ConflictId!.Value);
    }

    private static async Task<decimal> MoneyAsync(Guid campusPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campusId = await context.Campuses.Where(c => c.PublicId == campusPublicId).Select(c => c.Id).SingleAsync();
        var receipts = await context.FeeReceipts.CountAsync(r => r.CampusId == campusId);
        var conflicts = await context.DualPaymentConflicts.Where(c => c.CampusId == campusId).Select(c => c.ExcessAmount).ToListAsync();
        return receipts + conflicts.Sum();
    }

    /// <summary>A role with the OfflineSync right for every campus; the person is assigned to the campus only when asked.</summary>
    private static async Task GiveOfflineSyncRightAsync(int schoolId, string userId, Guid campusPublicId, bool canApprove, bool assignCampus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EducationPortal.Infrastructure.Identity.ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Sync resolver");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.OfflineSync);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.PublicId == campusPublicId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: canApprove, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Resolver", null, "Sync", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        if (assignCampus)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));
            await context.SaveChangesAsync();
        }

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }
}
