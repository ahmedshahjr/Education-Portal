using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Modules.Commands.UpdateModule;
using EducationPortal.Application.Transport.Commands.AddRouteStop;
using EducationPortal.Application.Transport.Commands.ApproveRouteChanges;
using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.UpdateTransportRoute;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Application.Transport.Queries.GetTransportRouteDetail;
using EducationPortal.Application.Transport.Queries.GetTransportRoutes;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>
/// Route changes are approved by a second person with the Approve right (EDP-90). The changes apply when saved; the
/// approval is a sign-off. Other campuses, other schools and a switched-off module are refused.
/// </summary>
public class TransportApprovalTests : TestBase
{
    [Test]
    public async Task ShouldWaitForASecondPersonAndRefuseWhoeverMadeAChange()
    {
        var (school, campus) = await ArrangeSchoolAsync("Route Approve", "route-approve.localhost");
        var route = await CreateRouteAsync(campus);

        var mine = await DetailAsync(route);
        mine.Approval.PendingSince.ShouldNotBeNull();
        mine.Approval.ChangedByMe.ShouldBeTrue();
        (await TestApp.SendAsync<IReadOnlyList<TransportRouteDto>>(new GetTransportRoutesQuery())).Single().PendingApproval.ShouldBeTrue();
        await Should.ThrowAsync<ForbiddenAccessException>(() => ApproveAsync(route, mine.Approval.ChangeNumber));

        await RunAsAsync(school, "approver@route-approve.local", approve: true);
        var seen = await DetailAsync(route);
        seen.Approval.ChangedByMe.ShouldBeFalse();
        await ApproveAsync(route, seen.Approval.ChangeNumber);

        var approved = await DetailAsync(route);
        approved.Approval.PendingSince.ShouldBeNull();
        approved.Approval.ApprovedAt.ShouldNotBeNull();
        (await Should.ThrowAsync<ValidationException>(() => ApproveAsync(route, approved.Approval.ChangeNumber))).Errors.ShouldContainKey("RouteId");
    }

    [Test]
    public async Task ShouldWaitAgainAfterAChangeAndRefuseAStaleApproval()
    {
        var (school, campus) = await ArrangeSchoolAsync("Route Stale", "route-stale.localhost");
        var route = await CreateRouteAsync(campus);
        var first = (await DetailAsync(route)).Approval.ChangeNumber;

        // The administrator adds a stop with a fee after the approver loaded the page.
        await TestApp.SendAsync<Guid>(new AddRouteStopCommand { RouteId = route, Name = "North gate", PickupTime = new TimeOnly(7, 10), Sequence = 1, MonthlyFee = 25 });

        await RunAsAsync(school, "approver@route-stale.local", approve: true);
        (await Should.ThrowAsync<ValidationException>(() => ApproveAsync(route, first))).Errors.ShouldContainKey("RouteId");
        await ApproveAsync(route, (await DetailAsync(route)).Approval.ChangeNumber);
    }

    [Test]
    public async Task ShouldNotAskForApprovalWhenNothingChanged()
    {
        var (school, campus) = await ArrangeSchoolAsync("Route Same", "route-same.localhost");
        var route = await CreateRouteAsync(campus);
        var number = (await DetailAsync(route)).Approval.ChangeNumber;

        await TestApp.SendAsync(new UpdateTransportRouteCommand { RouteId = route, Name = "North loop" });

        (await DetailAsync(route)).Approval.ChangeNumber.ShouldBe(number);
    }

    [Test]
    public async Task ShouldRefuseApprovalWithoutTheRightOrOnAnotherCampus()
    {
        var (school, campus) = await ArrangeSchoolAsync("Route Rights", "route-rights.localhost");
        var north = Campus.Create(school, "North", "0002");
        await TestApp.AddAsync(north);
        var atMain = await CreateRouteAsync(campus);
        var atNorth = await CreateRouteAsync(north.PublicId);

        await RunAsAsync(school, "viewer@route-rights.local", approve: false);
        await Should.ThrowAsync<ForbiddenAccessException>(() => ApproveAsync(atMain, 1));

        await RunAsAsync(school, "approver@route-rights.local", approve: true);
        await Should.ThrowAsync<ForbiddenAccessException>(() => ApproveAsync(atNorth, 1));
    }

    [Test]
    public async Task ShouldRefuseApprovalFromAnotherSchoolAndWhenTheModuleIsOff()
    {
        var (school, campus) = await ArrangeSchoolAsync("Route One", "route-one.localhost");
        var route = await CreateRouteAsync(campus);

        await TestApp.RunAsAdministratorAsync();
        var other = await TestApp.AddSchoolAsync("Route Two", "route-two.localhost");
        await TestApp.SubscribeAsync(other.Id, [ModuleCode.Transport]);
        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => ApproveAsync(route, 1));

        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(TransportModule(active: false));
        TestApp.UseTenant(school);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => ApproveAsync(route, 1));
        TestApp.UseTenant(TestApp.MasterSchoolId, isMaster: true);
        await TestApp.SendAsync(TransportModule(active: true));
    }

    private static UpdateModuleCommand TransportModule(bool active) => new()
    {
        Code = ModuleCode.Transport, Name = "Transport", Description = "Routes, vehicles and student transport.",
        IsCore = false, SortOrder = 170, IsDefaultEnabled = false, IsActive = active,
    };

    private static async Task<(int School, Guid Campus)> ArrangeSchoolAsync(string name, string domain)
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Transport]);
        TestApp.UseTenant(school.Id);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.Where(c => c.SchoolId == school.Id && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
        return (school.Id, campus);
    }

    private static Task<Guid> CreateRouteAsync(Guid campus) =>
        TestApp.SendAsync<Guid>(new CreateTransportRouteCommand { CampusId = campus, Name = "North loop" });

    private static Task<TransportRouteDetailDto> DetailAsync(Guid route) =>
        TestApp.SendAsync<TransportRouteDetailDto>(new GetTransportRouteDetailQuery { RouteId = route });

    private static Task ApproveAsync(Guid route, int changeNumber) =>
        TestApp.SendAsync(new ApproveRouteChangesCommand { RouteId = route, ChangeNumber = changeNumber });

    /// <summary>Signs in a clerk of the school's main campus with the View right on Transport, and Approve when asked.</summary>
    private static async Task RunAsAsync(int schoolId, string email, bool approve)
    {
        var userId = await TestApp.RunAsUserAsync(schoolId, email, TestApp.AdministratorPassword, []);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, email[..email.IndexOf('@')]);
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Transport);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, canView: true, canCreate: false, canEdit: false, canDelete: false, canApprove: approve, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Route", null, "Clerk", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
        TestApp.UseTenant(schoolId);
    }
}
