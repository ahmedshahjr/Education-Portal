using EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Timetable.Commands.AssignSubstitute;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.ExitClearances;

/// <summary>
/// Completing an exit cancels the leaver's substitute covers on or after the exit date (EDP-54). Covers before the exit date
/// stay as they were, and the lesson is uncovered again.
/// </summary>
public class ExitCancelsSubstituteCoverTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static DateOnly NextMonday()
    {
        var days = ((int)DayOfWeek.Monday - (int)Today.DayOfWeek + 7) % 7;
        return Today.AddDays(days == 0 ? 7 : days);
    }

    [Test]
    public async Task ShouldCancelTheLeaversCoverOnOrAfterTheExitDateWhenTheExitCompletes()
    {
        var school = await SetUpSchoolAsync("Exit Cover", "exit-cover.localhost");
        var campus = await TestApp.MainCampusIdAsync(school.Id);
        var absent = UserDetails.Create(school.Id, "Asad", null, "Absent", UserType.Teacher, null);
        await TestApp.AddAsync(absent);
        var offering = ClassOffering.Create(school.Id, campus, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var course = Course.Create(school.Id, offering.Id, "Math", absent.Id, campus);
        await TestApp.AddAsync(course);
        var slot = TimetableSlot.Create(school.Id, course.Id, campus, Weekday.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0), null);
        await TestApp.AddAsync(slot);
        var monday = NextMonday();
        var leave = LeaveApplication.Apply(school.Id, campus, absent.Id, LeaveType.Sick, monday, monday, 1, "Fever, doctor's note attached.");
        leave.Approve(null, 0, "test-approver", DateTimeOffset.UtcNow);
        await TestApp.AddAsync(leave);

        var substitute = UserDetails.Create(school.Id, "Hina", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(substitute);
        await TestApp.AddAsync(StaffProfile.CreateTeaching(
            school.Id, substitute.Id, campus, "EMP-HINA", StaffContractType.Permanent,
            new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1), Today, "B.Ed", 30, true));

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new AssignSubstituteCommand { SlotId = slot.PublicId, Date = monday, SubstituteId = substitute.PublicId });
        (await CoversAsync(school.Id, substitute.PublicId)).ShouldBe([(SubstitutionStatus.Covered, (string?)null)]);

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = await TestApp.MainCampusPublicIdAsync(school.Id),
            StaffId = substitute.PublicId,
            Type = ExitType.Resignation,
            ExitDate = monday,
            Reason = "Resigned to join another school",
        });
        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });

        var after = await CoversAsync(school.Id, substitute.PublicId);
        after.Count.ShouldBe(1);
        after[0].Status.ShouldBe(SubstitutionStatus.Cancelled);
        after[0].Reason.ShouldBe("The substitute left the school (exit completed).");
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.Timetable]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<List<(SubstitutionStatus Status, string? Reason)>> CoversAsync(int schoolId, Guid substitutePublicId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var substituteId = await context.UserDetails.Where(u => u.PublicId == substitutePublicId).Select(u => u.Id).SingleAsync();
        return await context.SubstituteAssignments
            .Where(a => a.SubstituteUserDetailsId == substituteId)
            .Select(a => new ValueTuple<SubstitutionStatus, string?>(a.Status, a.CancelReason))
            .ToListAsync();
    }
}
