using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentPortal.Queries.GetMyAchievements;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentPortal;

/// <summary>
/// A student's achievements (EDP-64). A student sees only their own, most recent first, and a school without the Clubs module
/// refuses the request.
/// </summary>
public class GetMyAchievementsTests : TestBase
{
    [Test]
    public async Task ShouldShowTheStudentOnlyTheirOwnAchievementsMostRecentFirst()
    {
        await SetUpAsync("Achievements Mine", "achievements-mine.localhost");

        var mine = await TestApp.SendAsync<IReadOnlyList<MyAchievementDto>>(new GetMyAchievementsQuery());

        mine.Select(a => a.Title).ToList().ShouldBe(["Chess cup", "Science fair"]);
        mine[0].Category.ShouldBe(AchievementCategory.Sports);
        mine[0].AchievedOn.ShouldBe(new DateOnly(2026, 6, 1));
    }

    [Test]
    public async Task ShouldRefuseTheAchievementsWhenTheClubsModuleIsOff()
    {
        await SetUpAsync("Achievements No Module", "achievements-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyAchievementDto>>(new GetMyAchievementsQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Clubs);
    }

    /// <summary>Records one achievement for the student, in a scope on the school's tenant (the row's tenant filter applies).</summary>
    private static async Task AddAchievementAsync(EntityIds school, int campusId, Guid studentPublicId, AchievementCategory category, string title, DateOnly achievedOn)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var studentId = await context.UserDetails.Where(u => u.PublicId == studentPublicId).Select(u => u.Id).SingleAsync();
        var profileId = await context.StudentProfiles.Where(s => s.UserDetailsId == studentId).Select(s => s.Id).SingleAsync();
        context.StudentAchievements.Add(StudentAchievement.Create(school.Id, campusId, profileId, null, category, title, achievedOn, null));
        await context.SaveChangesAsync();
    }

    /// <summary>A school with two students; Ali has two achievements and Zara one, and Ali is the signed-in student.</summary>
    private static async Task SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Clubs, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        var zara = await StudentPortalFixtures.AdmitAndEnrolAsync("Zara", offering.PublicId);
        await AddAchievementAsync(school, campusId, ali, AchievementCategory.Academic, "Science fair", new DateOnly(2026, 3, 1));
        await AddAchievementAsync(school, campusId, ali, AchievementCategory.Sports, "Chess cup", new DateOnly(2026, 6, 1));
        await AddAchievementAsync(school, campusId, zara, AchievementCategory.Arts, "Painting prize", new DateOnly(2026, 4, 1));

        var accountId = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);
    }
}
