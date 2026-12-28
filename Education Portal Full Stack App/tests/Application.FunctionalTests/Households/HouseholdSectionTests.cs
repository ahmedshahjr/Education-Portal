using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Dtos;
using EducationPortal.Application.Households.Queries.GetHouseholdProfile;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Households;

/// <summary>
/// A household sibling shows the section the student is in, from the class roster (EDP-31). The student is enrolled in the class
/// into the class, so the roster accepts them (a student not enrolled in the class is refused).
/// </summary>
public class HouseholdSectionTests : TestBase
{
    [Test]
    public async Task ShouldShowTheSectionOfEachSiblingInTheProfile()
    {
        var school = await TestApp.AddSchoolAsync("Profile Section", "profile-section.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, "admin@profile-section.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        var offering = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 5,
            SeatsAvailable = 5,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
        var student = await AdmitAsync("Hassan", "Qureshi");
        await TestApp.SendAsync(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering });

        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-SEC" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = family, StudentId = student, Reason = "Registration" });
        var section = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offering, Name = "Grade 1 - A" });
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = section, StudentIds = [student] });

        var profile = await TestApp.SendAsync<HouseholdProfileDto>(new GetHouseholdProfileQuery(family));

        profile.Siblings.ShouldHaveSingleItem().Section.ShouldBe("Grade 1 - A");
    }

    private static async Task<Guid> AdmitAsync(string firstName, string lastName) =>
        await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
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

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
