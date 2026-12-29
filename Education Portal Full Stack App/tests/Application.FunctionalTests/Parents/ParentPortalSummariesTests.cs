using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyChildSummaries;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// The parent's household header (EDP-65): each linked child with the class level of the active enrolment and the first campus.
/// Only linked children appear.
/// </summary>
public class ParentPortalSummariesTests : TestBase
{
    private static readonly ModuleCode[] ModulesWithStudents =
    [
        ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup,
    ];

    [Test]
    public async Task ShouldShowTheLinkedChildsClassLevelAndCampus()
    {
        var setUp = await ParentFixtures.SetUpAsync("Household Header", "household-header.localhost", ModulesWithStudents);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = setUp.AliId, CampusIds = [setUp.CampusId] });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        var children = await TestApp.SendAsync<IReadOnlyList<MyChildSummaryDto>>(new GetMyChildSummariesQuery());

        var ali = children.ShouldHaveSingleItem();
        ali.Id.ShouldBe(setUp.AliId);
        ali.FirstName.ShouldBe("Ali");
        ali.ClassLevel.ShouldBe(ClassLevel.Class1);
        ali.CampusName.ShouldBe("Main campus");
    }

    [Test]
    public async Task ShouldNotShowAChildNotLinkedToTheParent()
    {
        var setUp = await ParentFixtures.SetUpAsync("Household Unlinked", "household-unlinked.localhost", ModulesWithStudents);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);

        var children = await TestApp.SendAsync<IReadOnlyList<MyChildSummaryDto>>(new GetMyChildSummariesQuery());

        children.Select(c => c.Id).ShouldNotContain(setUp.ZaraId);
    }
}
