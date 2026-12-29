using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Dashboard.Cards;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;
using EducationPortal.Application.HrPayroll.Common;
using EducationPortal.Application.HrPayroll.Queries.GetStaffClearanceHistory;
using EducationPortal.Application.HrPayroll.Queries.GetStaffClearances;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// Staff clearances for gated duties (EDP-53): a clearance is recorded pending, verified only with a future expiry date, shown
/// with its standing on the day, and clears a gated duty only while it is verified and unexpired. Each use case is tested for
/// the valid case, the rejected case and the denial cases (another school, a campus the user is not assigned to, a module off).
/// </summary>
public class StaffClearanceTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldRecordAPendingClearanceAndListItWithItsStanding()
    {
        var school = await SetUpSchoolAsync("Clearance One", "clearance-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Imran", "Driver");

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });

        var list = await TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campus });
        var row = list.ShouldHaveSingleItem();
        row.Id.ShouldBe(id);
        row.StaffName.ShouldBe("Imran Driver");
        row.Type.ShouldBe(ClearanceType.DrivingLicence);
        row.Status.ShouldBe(ClearanceStatus.Pending);
        row.Standing.ShouldBe(ClearanceStanding.Pending);
    }

    [Test]
    public async Task ShouldVerifyAClearanceAndShowItExpiringSoonWithinThirtyDays()
    {
        var school = await SetUpSchoolAsync("Clearance Verify", "clearance-verify.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Asim", "Driver");

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(10) });

        var expiring = await TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campus, Standing = ClearanceStanding.ExpiringSoon });
        expiring.Select(c => c.Id).ShouldBe([id]);
    }

    [Test]
    public async Task ShouldCountOnlyExpiredAndExpiringClearancesOnTheHrDashboard()
    {
        var school = await SetUpSchoolAsync("Clearance Card", "clearance-card.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var soon = await AddStaffAsync(school.Id, "Kamran", "Driver");
        var later = await AddStaffAsync(school.Id, "Farah", "Guard");

        TestApp.UseTenant(school.Id);
        foreach (var (staff, days) in new[] { (soon, StaffClearance.ExpiryWarningDays), (later, StaffClearance.ExpiryWarningDays + 1) })
        {
            var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = staff, CampusId = campus, Type = ClearanceType.PoliceClearance });
            await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(days) });
        }

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.HrManager });

        dashboard.Cards.Single(c => c.Key == ClearanceExpiryCard.Key).Value.ShouldBe(1);
    }

    [Test]
    public async Task ShouldRefuseAVerifiedClearanceWithoutAnExpiryDateInTheFuture()
    {
        var school = await SetUpSchoolAsync("Clearance Expiry", "clearance-expiry.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var guard = await AddStaffAsync(school.Id, "Bilal", "Guard");

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = guard, CampusId = campus, Type = ClearanceType.GoodConductCertificate });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateStaffClearanceStatusCommand
        {
            Id = id,
            Status = ClearanceStatus.Verified,
            ExpiryDate = Today,
        }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UpdateStaffClearanceStatusCommand
        {
            Id = id,
            Status = ClearanceStatus.Verified,
        }));
    }

    [Test]
    public async Task ShouldRefuseASecondClearanceOfTheSameTypeForThePerson()
    {
        var school = await SetUpSchoolAsync("Clearance Twice", "clearance-twice.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var teacher = await AddStaffAsync(school.Id, "Hina", "Teacher");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = teacher, CampusId = campus, Type = ClearanceType.TeachingPermit });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Type = ClearanceType.TeachingPermit,
        }));
    }

    [Test]
    public async Task ShouldClearADutyOnlyWhileTheClearanceIsVerifiedAndUnexpired()
    {
        var school = await SetUpSchoolAsync("Clearance Gate", "clearance-gate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Omar", "Driver");
        var staffId = await StaffIdAsync(school.Id, driver);

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });

        await Should.ThrowAsync<ClearanceRequiredException>(() => GateAsync(school.Id, staffId));

        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(90) });
        await GateAsync(school.Id, staffId);

        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Failed });
        await Should.ThrowAsync<ClearanceRequiredException>(() => GateAsync(school.Id, staffId));
    }

    [Test]
    public async Task ShouldShowAVerifiedClearanceAsExpiredOnceItsDateHasPassed()
    {
        var school = await SetUpSchoolAsync("Clearance Expired", "clearance-expired.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Zain", "Driver");
        var staffId = await StaffIdAsync(school.Id, driver);

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(30) });

        // Time passes: the stored date is moved into the past, as it would be after a day.
        using (var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope())
        {
            TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await context.StaffClearances.Where(c => c.PublicId == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.ExpiryDate, Today.AddDays(-1)));
        }

        var expired = await TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campus, Standing = ClearanceStanding.Expired });
        expired.Select(c => c.Id).ShouldBe([id]);
        await Should.ThrowAsync<ClearanceRequiredException>(() => GateAsync(school.Id, staffId));
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsClearance()
    {
        var one = await SetUpSchoolAsync("Clearance Isolation One", "clearance-iso-one.localhost");
        var two = await SetUpSchoolAsync("Clearance Isolation Two", "clearance-iso-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        var staffOfTwo = await AddStaffAsync(two.Id, "Sara", "Other");

        TestApp.UseTenant(two.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = staffOfTwo, CampusId = campusOfTwo, Type = ClearanceType.PoliceClearance });

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campusOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Failed }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Clearance Campus", "clearance-campus.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Tariq", "Driver");
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.RunAsUserAsync(school.Id, "clerk@clearance-campus.localhost", TestApp.AdministratorPassword, []);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campus }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceHistoryDto>>(new GetStaffClearanceHistoryQuery { Id = id }));
    }

    [Test]
    public async Task ShouldRefuseTheHrPayrollModuleWhenItIsNotEnabledForTheSchool()
    {
        var school = await TestApp.AddSchoolAsync("Clearance Module", "clearance-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@clearance-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);

        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceDto>>(new GetStaffClearancesQuery { CampusId = campus }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceHistoryDto>>(new GetStaffClearanceHistoryQuery { Id = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseVerifyingWithoutTheApproveRight()
    {
        var school = await SetUpSchoolAsync("Clearance Approve", "clearance-approve.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Kamran", "Driver");

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });

        // A clerk holds Edit on HR and payroll, but not Approve.
        var clerk = await TestApp.RunAsUserAsync(school.Id, "clerk@clearance-approve.localhost", TestApp.AdministratorPassword, []);
        await GiveClerkRoleAsync(school.Id, clerk);
        await AssignMainCampusAsync(school.Id, clerk);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new UpdateStaffClearanceStatusCommand
        {
            Id = id,
            Status = ClearanceStatus.Verified,
            ExpiryDate = Today.AddDays(90),
        }));

        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Failed });
    }

    [Test]
    public async Task ShouldListEveryStatusOfAClearanceNewestFirst()
    {
        var school = await SetUpSchoolAsync("Clearance History", "clearance-history.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Kamran", "Driver");

        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(90) });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Failed, ExpiryDate = Today.AddDays(90) });

        var history = await TestApp.SendAsync<IReadOnlyList<StaffClearanceHistoryDto>>(new GetStaffClearanceHistoryQuery { Id = id });

        history.Select(h => h.Status).ShouldBe([ClearanceStatus.Failed, ClearanceStatus.Verified, ClearanceStatus.Pending]);
        history.Select(h => h.ExpiryDate).ShouldBe([Today.AddDays(90), Today.AddDays(90), null]);
        history.ShouldAllBe(h => h.ActorName != null);
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsClearanceHistory()
    {
        var school = await SetUpSchoolAsync("History Own", "history-own.localhost");
        var other = await SetUpSchoolAsync("History Other", "history-other.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Nasir", "Driver");
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });

        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StaffClearanceHistoryDto>>(new GetStaffClearanceHistoryQuery { Id = id }));
    }

    /// <summary>Makes the account a person of the school and assigns that person to the main campus (UserCampuses, ADR-022).</summary>
    private static async Task AssignMainCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Teacher", null, "One", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    /// <summary>Gives the user a role of the school that holds View and Edit, and not Approve, in HR and payroll.</summary>
    private static async Task GiveClerkRoleAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Clerk");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: true, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<int> StaffIdAsync(int schoolId, Guid publicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.PublicId == publicId).Select(u => u.Id).SingleAsync();
    }

    /// <summary>Runs the guard a gated duty calls, for the school's tenant.</summary>
    private static async Task GateAsync(int schoolId, int staffId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        await StaffClearanceRules.EnsureClearedAsync(context, TimeProvider.System, staffId, ClearanceType.DrivingLicence, CancellationToken.None);
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
