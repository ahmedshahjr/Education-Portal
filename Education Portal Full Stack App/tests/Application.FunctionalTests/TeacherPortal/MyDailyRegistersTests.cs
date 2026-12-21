using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.TeacherPortal.Queries.GetMyDailyRegisters;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.TeacherPortal;

/// <summary>
/// My attendance registers (EDP-63): for each of the teacher's courses, whether the day's register is saved and locked. Another
/// teacher's course never shows, an account with no linked person sees none, and the Attendance module must be on.
/// </summary>
public class MyDailyRegistersTests : TestBase
{
    private const string Domain = "my-registers.localhost";

    private static readonly DateOnly Day = new(2027, 1, 4);

    [Test]
    public async Task ShouldListTheSavedAndLockedStateOfEachOwnCourseOnly()
    {
        var school = await TestApp.AddSchoolAsync("My Registers School", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Attendance, ModuleCode.AcademicSetup, ModuleCode.Students]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var sara = UserDetails.Create(school.Id, "Sara", null, "Ali", UserType.Teacher, null);
        var omar = UserDetails.Create(school.Id, "Omar", null, "Khan", UserType.Teacher, null);
        await TestApp.AddAsync(sara);
        await TestApp.AddAsync(omar);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var math = Course.Create(school.Id, offering.Id, "Math", sara.Id, campusId);
        var art = Course.Create(school.Id, offering.Id, "Art", sara.Id, campusId);
        var science = Course.Create(school.Id, offering.Id, "Science", omar.Id, campusId);
        await TestApp.AddAsync(math);
        await TestApp.AddAsync(art);
        await TestApp.AddAsync(science);

        var mathRegister = AttendanceRegister.Create(school.Id, campusId, math.Id, Day, null);
        mathRegister.Lock(null, DateTimeOffset.UtcNow);
        await TestApp.AddAsync(mathRegister);
        await TestApp.AddAsync(AttendanceRegister.Create(school.Id, campusId, science.Id, Day, null));

        var accountId = await CreateAccountForPersonAsync(school.Id, sara.PublicId, "sara@my-registers.localhost");
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        var registers = await TestApp.SendAsync<IReadOnlyList<MyDailyRegisterDto>>(new GetMyDailyRegistersQuery { Date = Day });

        registers.Select(r => (r.CourseName, r.Saved, r.Locked)).ShouldBe([("Art", false, false), ("Math", true, true)]);
    }

    [Test]
    public async Task ShouldListNothingForAnAccountWithNoLinkedPerson()
    {
        var school = await TestApp.AddSchoolAsync("No Person Registers", "no-person-registers.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Attendance]);
        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-person-registers.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        var registers = await TestApp.SendAsync<IReadOnlyList<MyDailyRegisterDto>>(new GetMyDailyRegistersQuery { Date = Day });

        registers.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheRegistersWhenTheAttendanceModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("No Attendance Registers", "no-attendance-registers.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Timetable]);
        var accountId = await TestApp.RunAsUserAsync(school.Id, "admin@no-attendance-registers.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, accountId, [Roles.Administrator]);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<MyDailyRegisterDto>>(new GetMyDailyRegistersQuery { Date = Day }));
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
