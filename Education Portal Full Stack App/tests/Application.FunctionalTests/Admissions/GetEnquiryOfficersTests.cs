using EducationPortal.Application.Admissions.Queries.GetEnquiryOfficers;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// The staff the enquiry officer picker offers (EDP-28). Covers that only staff (principal, teacher, other staff) on a
/// campus are listed, never students and never another school's staff, and the denial cases: the Admissions module off
/// and a user without the View right.
/// </summary>
public class GetEnquiryOfficersTests : TestBase
{
    [Test]
    public async Task ShouldListTheStaffOfTheSchoolButNotItsStudents()
    {
        var school = await TestApp.AddSchoolAsync("Officers Staff", "officers-staff.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, "admin@officers-staff.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var teacher = await AddPersonAsync(school.Id, UserType.Teacher, campusId, "Teacher");
        var student = await AddPersonAsync(school.Id, UserType.Student, campusId, "Pupil");

        var officers = await TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery());

        officers.Select(o => o.PersonId).ShouldContain(teacher.PublicId);
        officers.Select(o => o.PersonId).ShouldNotContain(student.PublicId);
        officers.Single(o => o.PersonId == teacher.PublicId).CampusIds.ShouldContain(await TestApp.MainCampusPublicIdAsync(school.Id));
    }

    [Test]
    public async Task ShouldNotListStaffOfAnotherSchool()
    {
        var one = await TestApp.AddSchoolAsync("Officers One", "officers-one.localhost");
        await TestApp.SubscribeAsync(one.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(one.Id, "admin@officers-one.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var two = await TestApp.AddSchoolAsync("Officers Two", "officers-two.localhost");
        var foreign = await AddPersonAsync(two.Id, UserType.Teacher, await TestApp.MainCampusIdAsync(two.Id), "Outsider");
        TestApp.UseTenant(one.Id);

        var officers = await TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery());

        officers.Select(o => o.PersonId).ShouldNotContain(foreign.PublicId);
    }

    [Test]
    public async Task ShouldRefuseWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Officers Module Off", "officers-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@officers-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery()));
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheViewRight()
    {
        var school = await TestApp.AddSchoolAsync("Officers No Right", "officers-no-right.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, "clerk@officers-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryOfficerDto>>(new GetEnquiryOfficersQuery()));
    }

    private static async Task<UserDetails> AddPersonAsync(int schoolId, UserType type, int campusId, string firstName)
    {
        var person = UserDetails.Create(schoolId, firstName, null, $"Officer{type}", type, null);
        await TestApp.AddAsync(person);
        await TestApp.AddAsync(UserCampus.Create(schoolId, person.Id, campusId));
        return person;
    }
}
