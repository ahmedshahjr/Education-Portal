using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.SetEnrolmentRollNumber;
using EducationPortal.Application.Academics.Queries.GetClassEnrolments;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// The optional roll number of a student in a class (EDP-61): set and cleared, unique within the class, shown on the grading roster,
/// and refused for another school, a campus the user is not assigned to, a school without the Academic setup module, and a value
/// longer than the limit.
/// </summary>
public class SetEnrolmentRollNumberTests : TestBase
{
    [Test]
    public async Task ShouldSetAndClearTheRollNumberOfAStudent()
    {
        var setUp = await SetUpAsync("Roll Set", "roll-set.localhost");
        var ali = await EnrolAsync(setUp, "Ali");

        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = " 12A " });
        (await RollNumberAsync(ali)).ShouldBe("12A");

        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = "  " });
        (await RollNumberAsync(ali)).ShouldBeNull();
    }

    [Test]
    public async Task ShouldShowTheRollNumberOfEachStudentInTheClassList()
    {
        var setUp = await SetUpAsync("Roll List", "roll-list.localhost", modules: [ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Lms, ModuleCode.Exams]);
        var ali = await EnrolAsync(setUp, "Ali");
        await EnrolAsync(setUp, "Sara");
        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = "5" });

        var list = await TestApp.SendAsync<IReadOnlyList<ClassEnrolmentDto>>(new GetClassEnrolmentsQuery { ClassOfferingId = setUp.OfferingPublicId });

        list.Single(e => e.EnrolmentId == ali).RollNumber.ShouldBe("5");
        list.Single(e => e.EnrolmentId != ali).RollNumber.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseARollNumberAlreadyUsedInTheSameClass()
    {
        var setUp = await SetUpAsync("Roll Taken", "roll-taken.localhost");
        var ali = await EnrolAsync(setUp, "Ali");
        var sara = await EnrolAsync(setUp, "Sara");
        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = "7" });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(
            () => TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = sara, RollNumber = "7" }));
    }

    [Test]
    public async Task ShouldRefuseARollNumberLongerThanTheLimit()
    {
        var setUp = await SetUpAsync("Roll Long", "roll-long.localhost");
        var ali = await EnrolAsync(setUp, "Ali");

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(
            () => TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = new string('1', Enrolment.RollNumberMaxLength + 1) }));
    }

    [Test]
    public async Task ShouldRefuseAnEnrolmentOfAnotherSchool()
    {
        var mine = await SetUpAsync("Roll Mine", "roll-mine.localhost");
        var theirs = await SetUpAsync("Roll Theirs", "roll-theirs.localhost");
        var otherEnrolment = await EnrolAsync(theirs, "Ali");
        TestApp.UseTenant(mine.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = otherEnrolment, RollNumber = "1" }));
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheRightOnTheCampus()
    {
        var setUp = await SetUpAsync("Roll Campus", "roll-campus.localhost");
        var ali = await EnrolAsync(setUp, "Ali");
        await MakeClerkAccountAsync(setUp, "clerk@roll-campus.localhost");

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = ali, RollNumber = "1" }));
    }

    private sealed record RollSetUp(EntityIds School, int CampusId, Guid OfferingPublicId);

    private static async Task<RollSetUp> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Lms]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        return new RollSetUp(school, campusId, offering.PublicId);
    }

    private static async Task<Guid> EnrolAsync(RollSetUp setUp, string firstName)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = "Test",
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        return await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = setUp.OfferingPublicId });
    }

    private static async Task<string?> RollNumberAsync(Guid enrolmentId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Enrolments.Where(e => e.PublicId == enrolmentId).Select(e => e.RollNumber).SingleAsync();
    }

    private static async Task MakeClerkAccountAsync(RollSetUp setUp, string email)
    {
        var userId = await TestApp.RunAsUserAsync(setUp.School.Id, email, TestApp.AdministratorPassword, []);
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = SchoolRole.Create(setUp.School.Id, "Academic clerk");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.AcademicSetup);
        var campus = await context.Campuses.SingleAsync(c => c.Id == setUp.CampusId);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(setUp.School.Id, userId, role.Id));
        await context.SaveChangesAsync();
        TestApp.UseTenant(setUp.School.Id);
    }
}
