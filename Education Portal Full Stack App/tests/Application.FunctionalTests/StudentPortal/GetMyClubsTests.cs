using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentPortal.Queries.GetMyClubs;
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
/// A student's clubs (EDP-64). A student sees the clubs they are a member of, never another student's, and a school without the
/// Clubs module refuses the request.
/// </summary>
public class GetMyClubsTests : TestBase
{
    private sealed record Setup(Guid MemberClubId);

    [Test]
    public async Task ShouldShowTheStudentOnlyTheClubsTheyBelongTo()
    {
        var setUp = await SetUpAsync("Clubs Mine", "clubs-mine.localhost");

        var mine = await TestApp.SendAsync<IReadOnlyList<MyClubDto>>(new GetMyClubsQuery());

        var club = mine.ShouldHaveSingleItem();
        club.Id.ShouldBe(setUp.MemberClubId);
        club.Name.ShouldBe("Robotics");
        club.Description.ShouldBe("Build and program robots.");
    }

    [Test]
    public async Task ShouldRefuseTheClubsWhenTheClubsModuleIsOff()
    {
        var setUp = await SetUpAsync("Clubs No Module", "clubs-no-module.localhost", modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyClubDto>>(new GetMyClubsQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Clubs);
    }

    /// <summary>Joins the student with the public id to the club, in a scope on the school's tenant (the row's tenant filter applies).</summary>
    private static async Task AddMembershipAsync(EntityIds school, Guid studentPublicId, int clubId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var studentId = await context.UserDetails.Where(u => u.PublicId == studentPublicId).Select(u => u.Id).SingleAsync();
        context.ClubMemberships.Add(ClubMembership.Create(school.Id, clubId, studentId));
        await context.SaveChangesAsync();
    }

    /// <summary>A school with two clubs on its campus; Ali is a member of Robotics only.</summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Clubs, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var robotics = Club.Create(school.Id, campusId, "Robotics", "Build and program robots.", 30);
        await TestApp.AddAsync(robotics);
        var chess = Club.Create(school.Id, campusId, "Chess", "Weekly matches.", 30);
        await TestApp.AddAsync(chess);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        await AddMembershipAsync(school, ali, robotics.Id);

        var accountId = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", ali);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);
        return new Setup(robotics.PublicId);
    }
}
