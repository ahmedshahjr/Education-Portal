using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Parents.Queries.GetMyChildren;
using EducationPortal.Application.Parents.Queries.GetMyChildSummaries;
using EducationPortal.Application.Parents.Queries.GetMyNotices;
using EducationPortal.Domain.Constants;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// Only a parent account may use the parent portal (EDP-65): the school's owner, or any other account that is not a parent's,
/// is refused with 403 rather than answered with an empty list.
/// </summary>
public class ParentPortalPersonaTests : TestBase
{
    [Test]
    public async Task ShouldRefuseTheSchoolsAdministratorWhoIsNotAPersonWithoutAnEmptyList()
    {
        var setUp = await ParentFixtures.SetUpAsync("Persona Owner", "persona-owner.localhost", ParentFixtures.ModulesWithParentCommunication);
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);

        await ShouldRefuseEveryPortalListAsync();
    }

    [Test]
    public async Task ShouldRefuseAStudentAccount()
    {
        var setUp = await ParentFixtures.SetUpAsync("Persona Student", "persona-student.localhost", ParentFixtures.ModulesWithParentCommunication);
        var accountId = await StudentPortal.StudentPortalFixtures.CreateStudentAccountAsync(setUp.School.Id, "persona-student.localhost", "ali", setUp.AliId);
        TestApp.RunAsExistingUser(setUp.School.Id, accountId, [Roles.Administrator]);

        await ShouldRefuseEveryPortalListAsync();
    }

    private static async Task ShouldRefuseEveryPortalListAsync()
    {
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<object>(new GetMyChildrenQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<object>(new GetMyChildSummariesQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<object>(new GetMyNoticesQuery()));
    }
}
