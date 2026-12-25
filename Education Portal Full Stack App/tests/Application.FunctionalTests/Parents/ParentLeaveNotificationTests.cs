using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A leave request from a parent queues an in-app notice to the campus principal (EDP-65). The notice goes to the same school only,
/// names no child, and a principal with no sign-in account gets none.
/// </summary>
public class ParentLeaveNotificationTests : TestBase
{
    [Test]
    public async Task ShouldQueueAnInAppNoticeToTheCampusPrincipalWhenALeaveRequestIsSent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave Notice", "parent-leave-notice.localhost", ParentFixtures.ModulesWithParentCommunication);

        // A principal of the campus, with a sign-in account, set as the campus principal.
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        var principal = UserDetails.Create(setUp.School.Id, "Campus", null, "Principal", UserType.Principal, null);
        await TestApp.AddAsync(principal);
        var principalAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "parent-leave-notice.localhost", "campusprincipal", principal.PublicId);
        await SetCampusPrincipalAsync(setUp, principal.Id);

        await ParentFixtures.ApplyLeaveForAliAsync(setUp, "Family wedding");

        var notices = await NoticesForAsync(setUp.School.Id, principalAccountId);
        var notice = notices.ShouldHaveSingleItem();
        notice.Channel.ShouldBe(OutboxChannel.InApp);
        notice.SourceKey.ShouldStartWith("leave:");
        notice.Body.ShouldNotBeNull().ShouldNotContain("Ali");
        notice.Body.ShouldNotBeNull().ShouldNotContain("Family wedding");
    }

    [Test]
    public async Task ShouldQueueNoNoticeForACampusPrincipalWithNoSignInAccount()
    {
        var setUp = await ParentFixtures.SetUpAsync("Parent Leave No Account", "parent-leave-no-account.localhost", ParentFixtures.ModulesWithParentCommunication);

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        var principal = UserDetails.Create(setUp.School.Id, "No", null, "Account", UserType.Principal, null);
        await TestApp.AddAsync(principal);
        await SetCampusPrincipalAsync(setUp, principal.Id);

        await ParentFixtures.ApplyLeaveForAliAsync(setUp);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.OutboxMessages.CountAsync(m => m.SourceKey.StartsWith("leave:"))).ShouldBe(0);
    }

    private static async Task SetCampusPrincipalAsync(ParentSetup setUp, int principalId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.School.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.SingleAsync(c => c.PublicId == setUp.CampusId);
        context.Entry(campus).Property("PrincipalUserDetailsId").CurrentValue = principalId;
        await context.SaveChangesAsync();
    }

    private static async Task<List<OutboxMessage>> NoticesForAsync(int schoolId, string accountId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages.AsNoTracking()
            .Where(m => m.RecipientAccountId == accountId && m.SourceKey.StartsWith("leave:"))
            .ToListAsync();
    }
}
