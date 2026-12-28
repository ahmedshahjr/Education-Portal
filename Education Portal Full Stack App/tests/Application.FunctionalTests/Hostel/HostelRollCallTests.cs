using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Hostel.Commands.AllocateHostelBed;
using EducationPortal.Application.Hostel.Commands.RecordHostelRollCall;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Hostel.Queries.GetHostelRollCall;
using EducationPortal.Application.Hostel.Queries.GetHostelStudentRollCalls;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Hostel;

/// <summary>
/// The nightly roll call of a hostel room (EDP-72). Each open bed is marked once a day. The Hostel module must be on, the user needs
/// the Create right on the room's campus, and a bed of another room or school is not found.
/// </summary>
public class HostelRollCallTests : TestBase
{
    private const string SchoolDomain = "roll-call-one.localhost";
    private const string OtherSchoolDomain = "roll-call-two.localhost";
    private static readonly DateOnly Admitted = new(2026, 4, 1);

    [Test]
    public async Task ShouldRecordTheRoomsRollCallOnceADayAndListTodaysMarks()
    {
        var school = await HostelBedTests.SetUpSchoolAsync("Roll Call", SchoolDomain);
        var campus = await HostelBedTests.MainCampusPublicIdAsync(school.Id);
        var offering = await HostelBedTests.ClassOfferingAsync(campus);
        var building = await HostelBedTests.CreateBuildingAsync(campus, "Roll House");
        var room = await HostelBedTests.CreateRoomAsync(building, "RC-1", bedCapacity: 2);
        var present = await HostelBedTests.AdmitAndEnrolAsync(offering, "Ali", "Khan");
        var absent = await HostelBedTests.AdmitAndEnrolAsync(offering, "Sara", "Ahmed");
        var presentBed = await AllocateAsync(room, present, Admitted);
        var absentBed = await AllocateAsync(room, absent, Admitted);

        var count = await TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = room,
            Marks = [new RollCallMark(presentBed, true), new RollCallMark(absentBed, false)],
        });
        count.ShouldBe(2);

        var rows = await TestApp.SendAsync<IReadOnlyList<HostelRollCallRowDto>>(new GetHostelRollCallQuery { RoomId = room });
        rows.Count.ShouldBe(2);
        rows.Single(r => r.AllocationId == presentBed).Present.ShouldBe(true);
        rows.Single(r => r.AllocationId == absentBed).Present.ShouldBe(false);

        var history = await TestApp.SendAsync<IReadOnlyList<HostelStudentRollCallDto>>(new GetHostelStudentRollCallsQuery { StudentId = absent });
        history.Single().Present.ShouldBeFalse();
        history.Single().RoomNumber.ShouldBe("RC-1");

        // The same room cannot be rolled twice in one day.
        var again = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = room,
            Marks = [new RollCallMark(presentBed, true)],
        }));
        again.Errors.ShouldContainKey("Marks");
    }

    [Test]
    public async Task ShouldRefuseMarksForBedsThatAreNotOpenInThatRoom()
    {
        var school = await HostelBedTests.SetUpSchoolAsync("Roll Call Beds", SchoolDomain);
        var campus = await HostelBedTests.MainCampusPublicIdAsync(school.Id);
        var offering = await HostelBedTests.ClassOfferingAsync(campus);
        var building = await HostelBedTests.CreateBuildingAsync(campus, "Bed House");
        var room = await HostelBedTests.CreateRoomAsync(building, "BD-1", bedCapacity: 1);
        var otherRoom = await HostelBedTests.CreateRoomAsync(building, "BD-2", bedCapacity: 1);
        var student = await HostelBedTests.AdmitAndEnrolAsync(offering, "Zara", "Malik");
        var bedInOtherRoom = await AllocateAsync(otherRoom, student, Admitted);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = room,
            Marks = [new RollCallMark(bedInOtherRoom, true)],
        }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = room,
            Marks = [new RollCallMark(Guid.NewGuid(), true)],
        }));
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolsRoomForTheRollCall()
    {
        var school = await HostelBedTests.SetUpSchoolAsync("Roll Call Tenant", SchoolDomain);
        var campus = await HostelBedTests.MainCampusPublicIdAsync(school.Id);
        var building = await HostelBedTests.CreateBuildingAsync(campus, "Tenant House");
        var room = await HostelBedTests.CreateRoomAsync(building, "TN-1", bedCapacity: 1);

        var other = await HostelBedTests.SetUpSchoolAsync("Roll Call Other", OtherSchoolDomain);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<HostelRollCallRowDto>>(new GetHostelRollCallQuery { RoomId = room }));
    }

    [Test]
    public async Task ShouldRefuseTheRollCallWhenTheHostelModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Roll Call Module Off", "roll-call-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.UsersRoles]);
        await TestApp.RunAsUserAsync(school.Id, "admin@roll-call-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = Guid.NewGuid(),
            Marks = [new RollCallMark(Guid.NewGuid(), true)],
        }));
    }

    [Test]
    public async Task ShouldRefuseTheRollCallForAUserWithoutTheCreateRight()
    {
        var school = await HostelBedTests.SetUpSchoolAsync("Roll Call No Right", SchoolDomain);
        var campus = await HostelBedTests.MainCampusPublicIdAsync(school.Id);
        var building = await HostelBedTests.CreateBuildingAsync(campus, "No Right House");
        var room = await HostelBedTests.CreateRoomAsync(building, "NR-1", bedCapacity: 1);
        await TestApp.RunAsUserAsync(school.Id, "reader@roll-call-no-right.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = room,
            Marks = [new RollCallMark(Guid.NewGuid(), true)],
        }));
    }

    [Test]
    public async Task ShouldRefuseTheRollCallOfARoomOnACampusTheUserIsNotAssignedTo()
    {
        var school = await HostelBedTests.SetUpSchoolAsync("Roll Call Campus", SchoolDomain);
        var main = await HostelBedTests.MainCampusPublicIdAsync(school.Id);
        var north = await HostelBedTests.AddCampusAsync(school.Id, "North", "0004");
        var offering = await HostelBedTests.ClassOfferingAsync(north);
        var northBuilding = await HostelBedTests.CreateBuildingAsync(north, "North House");
        var northRoom = await HostelBedTests.CreateRoomAsync(northBuilding, "N-1", bedCapacity: 1);
        var student = await HostelBedTests.AdmitAndEnrolAsync(offering, "Hira", "Shah");
        var bed = await AllocateAsync(northRoom, student, Admitted);

        var userId = await TestApp.RunAsUserAsync(school.Id, "warden@roll-call-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveHostelRightOnMainOnlyAsync(school.Id, userId, main);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<int>(new RecordHostelRollCallCommand
        {
            RoomId = northRoom,
            Marks = [new RollCallMark(bed, true)],
        }));
    }

    private static Task<Guid> AllocateAsync(Guid room, Guid student, DateOnly startDate) =>
        TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = student, StartDate = startDate });

    /// <summary>Gives the account the Hostel View and Create rights on the main campus only, and assigns it to that campus.</summary>
    private static async Task GiveHostelRightOnMainOnlyAsync(int schoolId, string userId, Guid mainPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.PublicId == mainPublicId);
        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Hostel);
        var role = SchoolRole.Create(schoolId, "Hostel warden");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: false, canView: true, canCreate: true, canEdit: false, canDelete: false, canApprove: false, canExport: false, canViewHistory: false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Hostel", null, "Warden", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
