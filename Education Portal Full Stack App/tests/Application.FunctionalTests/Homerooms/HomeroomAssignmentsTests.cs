using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Homerooms.Commands.AssignHomeroomTeacher;
using EducationPortal.Application.Homerooms.Queries.GetMyHomeroomSections;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Homerooms;

/// <summary>
/// Homeroom sections (EDP-63): an administrator names a teacher as the homeroom teacher of a section on a campus, and that
/// teacher sees the section in their own list. A section has one homeroom teacher, the teacher must be a teacher, and the
/// Academic setup module must be on.
/// </summary>
public class HomeroomAssignmentsTests : TestBase
{
    private const string Domain = "homerooms.localhost";

    [Test]
    public async Task ShouldShowTheSectionToItsHomeroomTeacherOnly()
    {
        var school = await TestApp.AddSchoolAsync("Homeroom School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup, ModuleCode.Attendance, ModuleCode.Students]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var sara = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var omar = UserDetails.Create(school.Id, "Omar", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(sara);
        await TestApp.AddAsync(omar);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);

        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@homerooms.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        var assignmentId = await TestApp.SendAsync<Guid>(new AssignHomeroomTeacherCommand
        {
            CampusId = await CampusPublicIdAsync(campusId),
            ClassOfferingId = offering.PublicId,
            Section = "A",
            TeacherId = sara.PublicId,
        });

        // The assignment is audited with the section's internal id, which the API never shows.
        var internalAssignmentId = (await InternalAssignmentIdAsync(assignmentId)).ToString();
        var audit = await TestApp.FindAuditEventsAsync(adminId);
        audit.ShouldContain(e => e.EventType == SecurityAuditEventType.HomeroomAssigned && e.TargetId == internalAssignmentId);

        var saraAccount = await CreateAccountForPersonAsync(school.Id, sara.PublicId, "sara@homerooms.localhost");
        TestApp.RunAsExistingUser(school.Id, saraAccount, [Roles.Administrator]);
        var mine = await TestApp.SendAsync<IReadOnlyList<MyHomeroomSectionDto>>(new GetMyHomeroomSectionsQuery());
        mine.Select(m => (m.Level, m.AcademicYear, m.Section)).ShouldBe([(ClassLevel.Class1.ToString(), "2026-27", "A")]);

        var omarAccount = await CreateAccountForPersonAsync(school.Id, omar.PublicId, "omar@homerooms.localhost");
        TestApp.RunAsExistingUser(school.Id, omarAccount, [Roles.Administrator]);
        (await TestApp.SendAsync<IReadOnlyList<MyHomeroomSectionDto>>(new GetMyHomeroomSectionsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseASectionThatAlreadyHasAHomeroomTeacher()
    {
        var school = await TestApp.AddSchoolAsync("Taken Section School", "taken-section.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var sara = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var omar = UserDetails.Create(school.Id, "Omar", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(sara);
        await TestApp.AddAsync(omar);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@taken-section.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);
        var campus = await CampusPublicIdAsync(campusId);
        await TestApp.SendAsync<Guid>(new AssignHomeroomTeacherCommand { CampusId = campus, ClassOfferingId = offering.PublicId, Section = "A", TeacherId = sara.PublicId });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignHomeroomTeacherCommand
        {
            CampusId = campus,
            ClassOfferingId = offering.PublicId,
            Section = "A",
            TeacherId = omar.PublicId,
        }));
    }

    [Test]
    public async Task ShouldRefuseAPersonWhoIsNotATeacher()
    {
        var school = await TestApp.AddSchoolAsync("Not Teacher School", "not-teacher-homeroom.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var pupil = UserDetails.Create(school.Id, "Ali", null, "Khan", UserType.Student, null);
        await TestApp.AddAsync(pupil);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var adminId = await TestApp.RunAsUserAsync(school.Id, "admin@not-teacher-homeroom.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminId, [Roles.Administrator]);

        var campus = await CampusPublicIdAsync(campusId);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AssignHomeroomTeacherCommand
        {
            CampusId = campus,
            ClassOfferingId = offering.PublicId,
            Section = "A",
            TeacherId = pupil.PublicId,
        }));
    }

    private static async Task<int> InternalAssignmentIdAsync(Guid publicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.HomeroomAssignments.Where(h => h.PublicId == publicId).Select(h => h.Id).SingleAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int campusId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Creates the login account of a person of the school, as staff do, and returns its id.</summary>
    private static async Task<string> CreateAccountForPersonAsync(int schoolId, Guid person, string email)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var internalId = await context.UserDetails.Where(u => u.PublicId == person).Select(u => u.Id).SingleAsync();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var (result, userId) = await identity.CreatePersonAccountAsync(schoolId, internalId, email, TestApp.AdministratorPassword);
        result.Succeeded.ShouldBeTrue();
        return userId;
    }
}
