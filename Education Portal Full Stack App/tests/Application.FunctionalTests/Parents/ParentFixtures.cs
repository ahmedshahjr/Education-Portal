using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.Parents.Commands.ApplyStudentLeave;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
namespace EducationPortal.Application.FunctionalTests.Parents;

/// <summary>
/// A school with one class and a Math course, a parent (Hina) with academic notices on for Ali, who is enrolled in the class, and Zara,
/// who is enrolled in the class but linked to no one. Shared by the parent portal tests (EDP-65).
/// </summary>
internal sealed record ParentSetup(EntityIds School, string ParentAccountId, Guid ParentPublicId, Guid AliId, Guid ZaraId, Guid MathCourseId, Guid CampusId, string SubmitterId, Guid GradingScaleId, string PrincipalId);

internal static class ParentFixtures
{
    /// <summary>The modules a school needs for the parent portal's academic screens and leave requests.</summary>
    internal static readonly ModuleCode[] ModulesWithParentCommunication =
    [
        ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.ParentCommunication,
    ];

    public static async Task<ParentSetup> SetUpAsync(string name, string domain, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Lms, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var teacher = UserDetails.Create(school.Id, "Sara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var math = Course.Create(school.Id, offering.Id, "Math", teacher.Id, campusId);
        await TestApp.AddAsync(math);
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);

        var submitterId = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var principalId = await TestApp.RunAsUserAsync(school.Id, $"principal@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);

        var ali = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        var zara = await StudentPortalFixtures.AdmitAndEnrolAsync("Zara", offering.PublicId);
        var parent = UserDetails.Create(school.Id, "Hina", null, "Parent", UserType.Parent, null);
        await TestApp.AddAsync(parent);
        var parentPublicId = parent.PublicId;

        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parentPublicId, StudentId = ali });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand
        {
            ParentId = parentPublicId,
            StudentId = ali,
            HasLegalCustody = true,
            CanCollectStudent = true,
            ReceivesAcademicNotices = true,
            ReceivesFinancialNotices = true,
        });

        var parentAccountId = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "hina", parentPublicId);
        TestApp.RunAsExistingUser(school.Id, submitterId, [Roles.Administrator]);
        return new ParentSetup(school, parentAccountId, parentPublicId, ali, zara, math.PublicId, await StudentPortalFixtures.CampusPublicIdAsync(school.Id), submitterId, scale.PublicId, principalId);
    }

    /// <summary>The leave a linked parent sends for Ali, once Ali is placed on the campus. Returns the request's public id.</summary>
    internal static async Task<Guid> ApplyLeaveForAliAsync(ParentSetup setUp, string reason = "Family wedding")
    {
        TestApp.RunAsExistingUser(setUp.School.Id, setUp.SubmitterId, [Roles.Administrator]);
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = setUp.AliId, CampusIds = [setUp.CampusId] });

        TestApp.RunAsExistingUser(setUp.School.Id, setUp.ParentAccountId, [Roles.Administrator]);
        return await TestApp.SendAsync<Guid>(new ApplyStudentLeaveCommand
        {
            StudentId = setUp.AliId, StartDate = new DateOnly(2027, 1, 10), EndDate = new DateOnly(2027, 1, 12), Reason = reason,
        });
    }

    /// <summary>Gives the account a staff person, the way a decision looks up who made it.</summary>
    internal static async Task LinkAccountToPersonAsync(int schoolId, string userId, string lastName)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var person = UserDetails.Create(schoolId, "Staff", null, lastName, UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
    }
}
