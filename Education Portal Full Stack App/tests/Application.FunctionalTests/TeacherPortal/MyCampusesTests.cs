using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.HrPayroll;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.Users;
using EducationPortal.Application.TeacherPortal.Queries.GetMyCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.TeacherPortal;

/// <summary>
/// The campuses a teacher can filter My Teaching Day by (EDP-18). The list comes from the signed-in person's own campus
/// assignments, so a teacher sees their own campus and an account with no linked staff record sees none.
/// </summary>
public class MyCampusesTests : TestBase
{
    private static string Password => TestApp.AdministratorPassword;

    [Test]
    public async Task ShouldListOnlyTheCampusesTheSignedInTeacherIsAssignedTo()
    {
        var school = await TestApp.AddSchoolAsync("My Campuses", "my-campuses.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-campuses.localhost", Password, [Roles.Administrator]);
        var teacher = await PersonAccountFixtures.AddPersonAsync(school.Id, "Rabia", "+923001230300");
        await AssignToMainCampusAsync(school.Id, teacher);
        await TestApp.RunAsUserAsync(school.Id, "rabia@my-campuses.localhost", Password, []);
        await PersonAccountFixtures.LinkAccountAsync("rabia@my-campuses.localhost", teacher);
        var campusName = await StaffRecordLookup.MainCampusNameAsync(school.Id);

        var mine = await TestApp.SendAsync<IReadOnlyList<MyCampusDto>>(new GetMyCampusesQuery());

        mine.ShouldHaveSingleItem().Name.ShouldBe(campusName);
    }

    /// <summary>Places a staff member on the school's main campus, as the school does when it assigns a teacher.</summary>
    private static async Task AssignToMainCampusAsync(int schoolId, int personId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campusId = await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.Id).SingleAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, personId, campusId));
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldRefuseAnAccountWithNoLinkedStaffRecord()
    {
        var school = await TestApp.AddSchoolAsync("My Campuses Unlinked", "my-campuses-unlinked.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        await TestApp.RunAsUserAsync(school.Id, "admin@my-campuses-unlinked.localhost", Password, [Roles.Administrator]);
        await TestApp.RunAsUserAsync(school.Id, "unlinked@my-campuses-unlinked.localhost", Password, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MyCampusDto>>(new GetMyCampusesQuery()));
    }
}
