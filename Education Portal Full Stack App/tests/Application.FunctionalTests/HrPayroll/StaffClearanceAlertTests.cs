using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using EducationPortal.Web.Jobs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.HrPayroll;

/// <summary>
/// The daily expiry alerts of EDP-53: a verified clearance that expires within 30 days gets one alert per expiry date, a
/// second run queues nothing new, and clearances that are not verified or expire later get none. The job acts as the master
/// tenant on its own scope, as the subscription lifecycle does.
/// </summary>
public class StaffClearanceAlertTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Test]
    public async Task ShouldQueueOneAlertForAClearanceExpiringWithinThirtyDaysAndNotTwice()
    {
        var school = await TestApp.AddSchoolAsync("Alerts One", "alerts-one.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@alerts-one.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Tariq", "Driver");

        TestApp.UseTenant(school.Id);
        var soon = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = soon, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(10) });

        var first = await RunJobAsync(DateTimeOffset.UtcNow);
        first.ShouldBe(1);
        var second = await RunJobAsync(DateTimeOffset.UtcNow);
        second.ShouldBe(0);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var alert = await context.StaffClearanceAlerts.SingleAsync();
        alert.ExpiryDate.ShouldBe(Today.AddDays(10));
        alert.SchoolId.ShouldBe(school.Id);
    }

    [Test]
    public async Task ShouldNotAlertForClearancesThatAreNotVerifiedOrExpireLater()
    {
        var school = await TestApp.AddSchoolAsync("Alerts Two", "alerts-two.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@alerts-two.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var pending = await AddStaffAsync(school.Id, "Ali", "Pending");
        var later = await AddStaffAsync(school.Id, "Noor", "Later");

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = pending, CampusId = campus, Type = ClearanceType.DrivingLicence });
        var laterId = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = later, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = laterId, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(90) });

        (await RunJobAsync(DateTimeOffset.UtcNow)).ShouldBe(0);
    }

    /// <summary>Runs the daily job as the master tenant, once, at <paramref name="now"/>.</summary>
    [Test]
    public async Task ShouldDeliverTheAlertOnceToTheSchoolsAdministratorsAndMarkItSent()
    {
        var school = await TestApp.AddSchoolAsync("Alerts Three", "alerts-three.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@alerts-three.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Tariq", "Driver");

        TestApp.UseTenant(school.Id);
        var clearance = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = clearance, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(10) });

        // The first run queues the alert and the outbox messages for the administrator; the second run queues nothing new.
        await RunJobAsync(DateTimeOffset.UtcNow);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow, CancellationToken.None);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var messages = await context.OutboxMessages.AsNoTracking()
            .Where(m => m.SchoolId == school.Id && m.SourceKey.StartsWith("staff-clearance:"))
            .ToListAsync();
        messages.Count.ShouldBe(2);
        messages.Single(m => m.Channel == OutboxChannel.InApp).Status.ShouldBe(OutboxStatus.Sent);
        messages.Single(m => m.Channel == OutboxChannel.Email).RecipientAccountId.ShouldNotBeNullOrEmpty();

        var alert = await context.StaffClearanceAlerts.AsNoTracking().SingleAsync();
        alert.SentAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldAlsoAlertTheCampusStaffWhoRecordOrVerifyClearances()
    {
        var school = await TestApp.AddSchoolAsync("Alerts Four", "alerts-four.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@alerts-four.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var driver = await AddStaffAsync(school.Id, "Tariq", "Driver");
        TestApp.UseTenant(school.Id);
        var clearance = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = driver, CampusId = campus, Type = ClearanceType.DrivingLicence });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = clearance, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddDays(10) });

        var hr = await AddCampusAccountAsync(school.Id, "hr@alerts-four.localhost", canEdit: true, canApprove: false);
        var principal = await AddCampusAccountAsync(school.Id, "principal@alerts-four.localhost", canEdit: false, canApprove: true);
        var viewer = await AddCampusAccountAsync(school.Id, "viewer@alerts-four.localhost", canEdit: false, canApprove: false);

        await RunJobAsync(DateTimeOffset.UtcNow);
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow, CancellationToken.None);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var recipients = await context.OutboxMessages.AsNoTracking()
            .Where(m => m.SchoolId == school.Id && m.SourceKey.StartsWith("staff-clearance:") && m.Channel == OutboxChannel.InApp)
            .Select(m => m.RecipientAccountId)
            .ToListAsync();
        recipients.ShouldContain(hr);
        recipients.ShouldContain(principal);
        recipients.ShouldNotContain(viewer);
    }

    /// <summary>Creates an account of a person on the main campus whose role holds View and the given rights in HR and payroll.</summary>
    private static async Task<string> AddCampusAccountAsync(int schoolId, string email, bool canEdit, bool canApprove)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Campus", null, "Staff", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = new ApplicationUser { UserName = email, Email = email, SchoolId = schoolId, UserDetailsId = person.Id };
        (await userManager.CreateAsync(user, TestApp.AdministratorPassword)).Succeeded.ShouldBeTrue();

        var role = SchoolRole.Create(schoolId, email);
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: false, canView: true, canCreate: false, canEdit: canEdit, canDelete: false, canApprove: canApprove, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, user.Id, role.Id));
        await context.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<int> RunJobAsync(DateTimeOffset now) =>
        (await StaffClearanceAlertJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, now, CancellationToken.None))
        ?? throw new InvalidOperationException("The master tenant is missing.");

    private static async Task<Guid> AddStaffAsync(int schoolId, string firstName, string lastName)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = UserType.Teacher });
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
