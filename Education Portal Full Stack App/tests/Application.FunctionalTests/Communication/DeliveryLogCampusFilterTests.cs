using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Communication.Commands.RetryDelivery;
using EducationPortal.Application.Communication.Queries.GetDeliveryLogs;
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
using static EducationPortal.Application.FunctionalTests.Communication.CommunicationTestHelpers;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The delivery log can be filtered by campus (EDP-48). The filter must be a campus the user may see (403 otherwise) and a
/// campus of the same school (404 otherwise). Without the filter, a campus-restricted user sees the school-wide messages and
/// the messages of their own campuses, never another campus's. A disabled module refuses the filter.
/// </summary>
public class DeliveryLogCampusFilterTests : TestBase
{
    private const string RestrictedEmail = "restricted@school1.local";

    [Test]
    public async Task ShouldFilterTheDeliveryLogByCampusAndLeaveSchoolWideMessagesOut()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var main = await TestApp.MainCampusIdAsync(school.Id);
        var second = await AddCampusAsync(school.Id, "Second", "2002");
        await QueueAsync(school.Id, main, "Main campus notice", "main-1");
        await QueueAsync(school.Id, second, "Second campus notice", "second-1");
        await QueueAsync(school.Id, null, "School-wide notice", "school-1");
        using var admin = await SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);

        var mainOnly = await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = await PublicIdAsync(school.Id, main) });
        mainOnly.Select(l => l.Subject).ShouldBe(["Main campus notice"]);

        var secondOnly = await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = await PublicIdAsync(school.Id, second) });
        secondOnly.Select(l => l.Subject).ShouldBe(["Second campus notice"]);

        (await GetJsonAsync(admin, $"/api/DeliveryLogs?campusId={await PublicIdAsync(school.Id, second)}")).GetArrayLength().ShouldBe(1);
        (await GetJsonAsync(admin, "/api/DeliveryLogs")).GetArrayLength().ShouldBe(3);
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserCannotSeeAndHideItsMessagesWhenNoCampusIsChosen()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var main = await TestApp.MainCampusIdAsync(school.Id);
        var second = await AddCampusAsync(school.Id, "Second", "2002");
        await QueueAsync(school.Id, main, "Main campus notice", "main-1");
        await QueueAsync(school.Id, second, "Second campus notice", "second-1");
        await QueueAsync(school.Id, null, "School-wide notice", "school-1");
        var userId = await TestApp.RunAsUserAsync(school.Id, RestrictedEmail, TestApp.AdministratorPassword, []);
        await GiveParentCommunicationViewOnMainCampusOnlyAsync(school.Id, userId, main);
        TestApp.UseTenant(school.Id);

        // The restricted user is assigned to the main campus only, so the second campus is refused.
        var secondPublicId = await PublicIdAsync(school.Id, second);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = secondPublicId }));

        // With no campus chosen, the school-wide message and the main campus's message show; the second campus's do not.
        var visible = await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery());
        visible.Select(l => l.Subject).OrderBy(x => x).ShouldBe(["Main campus notice", "School-wide notice"]);
    }

    [Test]
    public async Task ShouldNotResolveACampusOfAnotherSchool()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var other = await SetUpSchoolAsync("School Two", OtherSchoolDomain);
        var otherCampus = await TestApp.MainCampusPublicIdAsync(other.Id);
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = otherCampus }));
    }

    [Test]
    public async Task ShouldRefuseTheCampusFilterWhenTheParentCommunicationModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("School One", SchoolDomain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, AdminEmail, TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var main = await TestApp.MainCampusPublicIdAsync(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = main }));
    }

    [Test]
    public async Task ShouldRefuseRetryingAMessageOfACampusTheUserCannotEditAndAllowTheirOwnCampus()
    {
        var school = await SetUpSchoolAsync("School One", SchoolDomain);
        var main = await TestApp.MainCampusIdAsync(school.Id);
        var second = await AddCampusAsync(school.Id, "Second", "2002");
        await QueueAsync(school.Id, main, "Main campus notice", "main-1");
        await QueueAsync(school.Id, second, "Second campus notice", "second-1");
        await DeadLetterAsync(school.Id, "Main campus notice", "InvalidOperationException");
        await DeadLetterAsync(school.Id, "Second campus notice", "InvalidOperationException");
        var userId = await TestApp.RunAsUserAsync(school.Id, RestrictedEmail, TestApp.AdministratorPassword, []);
        await GiveParentCommunicationViewOnMainCampusOnlyAsync(school.Id, userId, main, canEdit: true);
        TestApp.UseTenant(school.Id);

        // The Edit right holds on the main campus only: the second campus's dead letter is refused, the main campus's is retried.
        var secondMessage = await MessagePublicIdAsync(school.Id, "Second campus notice");
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new RetryDeliveryCommand { Id = secondMessage }));

        var mainMessage = await MessagePublicIdAsync(school.Id, "Main campus notice");
        await TestApp.SendAsync(new RetryDeliveryCommand { Id = mainMessage });
        var retried = await TestApp.SendAsync<IReadOnlyList<DeliveryLogDto>>(new GetDeliveryLogsQuery { CampusId = await PublicIdAsync(school.Id, main) });
        retried.Single().Status.ShouldBe(OutboxStatus.Queued);
    }

    /// <summary>Gives the account a role with the Parent communication View right (and Edit when asked) on the main campus, and a person assigned to that campus only.</summary>
    private static async Task GiveParentCommunicationViewOnMainCampusOnlyAsync(int schoolId, string userId, int mainCampusId, bool canEdit = false)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "Communication viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.ParentCommunication);
        var campus = await context.Campuses.SingleAsync(c => c.Id == mainCampusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, canEdit, false, false, false, false));

        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Restricted", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, mainCampusId));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
