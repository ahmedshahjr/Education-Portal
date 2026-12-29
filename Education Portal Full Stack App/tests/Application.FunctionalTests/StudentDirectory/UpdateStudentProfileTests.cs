using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentDirectory.Commands.UpdateStudentProfile;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentDirectory;

/// <summary>Correcting a student's profile (EDP-30): the edit, the restricted date of birth, and the denial cases.</summary>
public class UpdateStudentProfileTests : TestBase
{
    [Test]
    public async Task ShouldCorrectTheProfileAndAuditTheChangedFieldsWithoutValues()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Edit Profile", "edit-profile.localhost");
        var student = await EnrolledStudentAsync(school.Id);

        await TestApp.SendAsync(Command(student) with { City = "Karachi", DateOfBirth = new DateOnly(2014, 4, 1) });

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));
        profile.City.ShouldBe("Karachi");
        profile.DateOfBirth.ShouldBe(new DateOnly(2014, 4, 1));
        (await UpdateAuditDetailsAsync(student)).ShouldBe(["fields=DateOfBirth,City"]);
    }

    [Test]
    public async Task ShouldRefuseANewDateOfBirthWithoutTheApproveRightButAllowOtherFields()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Edit Restricted", "edit-restricted.localhost");
        var student = await EnrolledStudentAsync(school.Id);
        var person = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Ella", LastName = "Editor", UserType = UserType.Teacher, Phone = "+15555550191" });
        var account = await StudentDirectoryTests.CreateAccountForPersonAsync(school.Id, person, "ella@edit-restricted.localhost");
        await StudentDirectoryTests.GiveStudentsEditAsync(school.Id, account);
        TestApp.RunAsExistingUser(school.Id, account, []);
        TestApp.UseTenant(school.Id);

        await TestApp.SendAsync(Command(student) with { City = "Multan" });
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Command(student) with { DateOfBirth = new DateOnly(2014, 4, 1) }));
    }

    [Test]
    public async Task ShouldRefuseAnAgeOutsideTheAdmissionRules()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Edit Age", "edit-age.localhost");
        var student = await EnrolledStudentAsync(school.Id);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Command(student) with { DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow) }));
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolsStudent()
    {
        var theirs = await StudentDirectoryTests.SetUpSchoolAsync("Edit Theirs", "edit-theirs.localhost");
        var student = await EnrolledStudentAsync(theirs.Id);
        var mine = await StudentDirectoryTests.SetUpSchoolAsync("Edit Mine", "edit-mine.localhost");
        TestApp.UseTenant(mine.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(Command(student)));
    }

    private static async Task<List<string?>> UpdateAuditDetailsAsync(Guid student)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents
            .Where(e => e.EventType == SecurityAuditEventType.StudentProfileUpdated && e.TargetId == student.ToString())
            .Select(e => e.Details)
            .ToListAsync();
    }

    private static async Task<Guid> EnrolledStudentAsync(int schoolId)
    {
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(schoolId);
        TestApp.UseTenant(schoolId);
        var student = await StudentDirectoryTests.AdmitAsync("Ali", "Khan");
        await StudentDirectoryTests.EnrolAsync(student, await StudentDirectoryTests.ClassOfferingAsync(campus));
        return student;
    }

    /// <summary>The profile as <see cref="StudentDirectoryTests.AdmitAsync"/> writes it, so each test changes only what it names.</summary>
    private static UpdateStudentProfileCommand Command(Guid student) => new()
    {
        StudentId = student,
        FirstName = "Ali",
        LastName = "Khan",
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        GuardianPhone = "+15555550100",
    };
}
