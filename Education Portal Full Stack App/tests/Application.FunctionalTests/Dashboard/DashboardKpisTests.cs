using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Dashboard;

/// <summary>
/// The live KPI cards of the school dashboard (EDP-50). The active-students card counts each active student once, only in the
/// campuses the user may view and only for the school asking. The card is left out when the Students module is off for the school.
/// </summary>
public class DashboardKpisTests : TestBase
{
    [Test]
    public async Task ShouldCountActiveStudentsOnceAcrossTheCampusesTheSchoolHasAndLeaveOutAnotherSchool()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard One", "dashboard-one.localhost");
        await TestApp.SubscribeAsync(school.Id, []);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-one.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);
        var ali = await TestApp.SendAsync<Guid>(AdmissionFor("Ali"));
        var sara = await TestApp.SendAsync<Guid>(AdmissionFor("Sara"));
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = ali, CampusIds = [campusId] });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = sara, CampusIds = [campusId] });

        var other = await TestApp.AddSchoolAsync("Dashboard Two", "dashboard-two.localhost");
        await TestApp.SubscribeAsync(other.Id, []);
        await TestApp.RunAsUserAsync(other.Id, "admin@dashboard-two.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(other.Id);
        var otherStudent = await TestApp.SendAsync<Guid>(AdmissionFor("Zain"));
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = otherStudent, CampusIds = [await TestApp.MainCampusPublicIdAsync(other.Id)] });

        TestApp.UseTenant(school.Id);
        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        var card = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStudentsKey);
        card.Value.ShouldBe(2);
        card.ByCampus.ShouldHaveSingleItem().Value.ShouldBe(2);
    }

    [Test]
    public async Task ShouldShowTheStudentsCardWithZeroWhenNoStudentsAreEnrolledYet()
    {
        // Students is a core module, so every school has it without a paid subscription. A school with no students shows zero, not no card.
        var school = await TestApp.AddSchoolAsync("Dashboard Empty", "dashboard-empty.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-empty.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());

        var card = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStudentsKey);
        card.Value.ShouldBe(0);
        card.ByCampus.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldCountStaffProfilesInTheCampusesTheSchoolHasAndShowTheStaffCardWithZero()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Staff", "dashboard-staff.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-staff.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusPublicIdAsync(school.Id);
        var dashboardBefore = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        var staffBefore = dashboardBefore.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStaffKey);
        staffBefore.Value.ShouldBe(0);

        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Malik", UserType = UserType.Teacher });
        await TestApp.SendAsync(new OnboardStaffCommand
        {
            UserDetailsId = teacher,
            CampusId = campusId,
            Track = StaffTrack.Teaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 5, 1),
            JoiningDate = new DateOnly(2024, 8, 1),
            HighestQualification = "MSc Mathematics",
            MaxWeeklyPeriods = 24,
            SubstituteEligible = true,
        });

        var dashboard = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery());
        var staff = dashboard.Cards.Single(c => c.Key == GetDashboardKpisQueryHandler.ActiveStaffKey);
        staff.Value.ShouldBe(1);
        staff.ByCampus.ShouldHaveSingleItem().Value.ShouldBe(1);
    }

    private static CreateStudentAdmissionCommand AdmissionFor(string firstName) => new()
    {
        FirstName = firstName,
        LastName = "Khan",
        DateOfBirth = new DateOnly(2015, 4, 1),
        Gender = Gender.Female,
        FatherName = "Test Father",
        Nationality = "Pakistani",
        Address = "1 Test Road",
        City = "Lahore",
        ClassApplied = "Class 1",
        GuardianPhone = "+15555550100",
        AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
    };
}
