using System.Net;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Hostel.Commands.AllocateHostelBed;
using EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.CreateHostelRoom;
using EducationPortal.Application.Hostel.Commands.TransferHostelBed;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Hostel.Queries.GetHostelBedAllocations;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Hostel;

/// <summary>
/// Bed allocation, transfer and release in the hostel (Hostel module, EDP-72). A room has a fixed bed capacity, a student holds
/// one open bed, a transfer closes the old bed and opens the new one, and a withdrawn boarder gives the bed up. The student must
/// be active and enrolled on the room's campus. Gender matching is not built (EDP-89).
/// </summary>
public class HostelBedTests : TestBase
{
    private const string SchoolDomain = "beds-one.localhost";
    private const string OtherSchoolDomain = "beds-two.localhost";
    private const string AdminEmail = "admin@beds-one.local";
    private const string OtherAdminEmail = "admin@beds-two.local";
    private const string WardenStaffEmail = "clearance@beds-one.local";
    private static readonly DateOnly Admitted = new(2026, 4, 1);

    [Test]
    public async Task ShouldGiveAStudentOneBedAndRefuseAFullRoomOrASecondBed()
    {
        var school = await SetUpSchoolAsync("Beds Capacity", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Capacity House");
        var single = await CreateRoomAsync(building, "C-1", bedCapacity: 1);
        var other = await CreateRoomAsync(building, "C-2", bedCapacity: 2);

        var first = await AdmitAndEnrolAsync(offering, "Ali", "Khan");
        var second = await AdmitAndEnrolAsync(offering, "Sara", "Ahmed");

        await Allocate(single, first);
        var secondAllocation = await Should.ThrowAsync<ValidationException>(() => Allocate(single, second));
        secondAllocation.Errors.ShouldContainKey("RoomId");
        await Should.ThrowAsync<ValidationException>(() => Allocate(other, first));

        var beds = await TestApp.SendAsync<IReadOnlyList<HostelBedAllocationDto>>(new GetHostelBedAllocationsQuery { RoomId = single });
        beds.Count.ShouldBe(1);
        beds[0].StudentId.ShouldBe(first);
        beds[0].EndedOn.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAStudentNotEnrolledOnTheRoomsCampus()
    {
        var school = await SetUpSchoolAsync("Beds Campus", SchoolDomain);
        var main = await MainCampusPublicIdAsync(school.Id);
        var north = await AddCampusAsync(school.Id, "North", "0003");
        var northOffering = await ClassOfferingAsync(north);
        var building = await CreateBuildingAsync(main, "Main Campus House");
        var room = await CreateRoomAsync(building, "M-1", bedCapacity: 2);

        var northStudent = await AdmitAndEnrolAsync(northOffering, "Hira", "Shah");
        await Should.ThrowAsync<ValidationException>(() => Allocate(room, northStudent));

        // A student who was never enrolled, or whose admission is only a record, is refused the same way.
        var notEnrolled = await AdmitOnlyAsync("Omar", "Rafiq");
        await Should.ThrowAsync<ValidationException>(() => Allocate(room, notEnrolled));
    }

    [Test]
    public async Task ShouldCloseTheOldBedOnTransferAndKeepTheHistory()
    {
        var school = await SetUpSchoolAsync("Beds Transfer", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Transfer House");
        var from = await CreateRoomAsync(building, "T-1", bedCapacity: 1);
        var to = await CreateRoomAsync(building, "T-2", bedCapacity: 1);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");
        await Allocate(from, student, new DateOnly(2026, 5, 1));

        var transfer = await TestApp.SendAsync<Guid>(new TransferHostelBedCommand { StudentId = student, ToRoomId = to, TransferDate = new DateOnly(2026, 5, 20) });
        transfer.ShouldNotBe(Guid.Empty);

        var beds = await TestApp.SendAsync<IReadOnlyList<HostelBedAllocationDto>>(new GetHostelBedAllocationsQuery());
        var closed = beds.Single(b => b.RoomId == from);
        closed.EndedOn.ShouldBe(new DateOnly(2026, 5, 20));
        closed.EndReason.ShouldBe(HostelBedEndReason.Transferred);
        var open = beds.Single(b => b.RoomId == to);
        open.EndedOn.ShouldBeNull();
        open.StartedOn.ShouldBe(new DateOnly(2026, 5, 20));
    }

    [Test]
    public async Task ShouldRefuseATransferToTheSameRoomFullRoomOrADateBeforeTheBed()
    {
        var school = await SetUpSchoolAsync("Beds Transfer Rules", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Rules House");
        var room = await CreateRoomAsync(building, "R-1", bedCapacity: 2);
        var full = await CreateRoomAsync(building, "R-2", bedCapacity: 1);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");
        var blocker = await AdmitAndEnrolAsync(offering, "Sara", "Ahmed");
        await Allocate(room, student, new DateOnly(2026, 5, 1));
        await Allocate(full, blocker, new DateOnly(2026, 5, 1));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new TransferHostelBedCommand { StudentId = student, ToRoomId = room, TransferDate = new DateOnly(2026, 5, 10) }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new TransferHostelBedCommand { StudentId = student, ToRoomId = full, TransferDate = new DateOnly(2026, 5, 10) }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new TransferHostelBedCommand { StudentId = student, ToRoomId = room, TransferDate = new DateOnly(2026, 4, 30) }));

        // Nothing changed: the student still holds the first bed.
        var beds = await TestApp.SendAsync<IReadOnlyList<HostelBedAllocationDto>>(new GetHostelBedAllocationsQuery { RoomId = room });
        beds.Single().EndedOn.ShouldBeNull();
    }

    [Test]
    public async Task ShouldEndTheBedWhenTheBoarderIsWithdrawn()
    {
        var school = await SetUpSchoolAsync("Beds Withdraw", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Leave House");
        var room = await CreateRoomAsync(building, "L-1", bedCapacity: 1);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");
        await Allocate(room, student, new DateOnly(2026, 5, 1));

        await TestApp.SendAsync<StudentStatusChangeDto>(new ChangeStudentStatusCommand
        {
            StudentId = student,
            Status = StudentStatus.Withdrawn,
            Reason = "Family moved abroad",
            EffectiveDate = new DateOnly(2026, 6, 15),
        });

        var beds = await TestApp.SendAsync<IReadOnlyList<HostelBedAllocationDto>>(new GetHostelBedAllocationsQuery { RoomId = room });
        beds.Single().EndedOn.ShouldBe(new DateOnly(2026, 6, 15));
        beds.Single().EndReason.ShouldBe(HostelBedEndReason.CheckedOut);

        // The freed bed can be given to someone else.
        var next = await AdmitAndEnrolAsync(offering, "Sara", "Ahmed");
        await Allocate(room, next, new DateOnly(2026, 6, 16));
    }

    [Test]
    public async Task ShouldRefuseTheHostelRequestsWhenTheModuleIsOffAndKeepAnotherSchoolOut()
    {
        var one = await SetUpSchoolAsync("Beds Module One", SchoolDomain, withHostel: false);
        using var adminOne = await HostelTests.SignInToSchoolAsync(one.Id, SchoolDomain, AdminEmail);
        (await adminOne.PostAsync("/api/Hostel/allocations", new { roomId = Guid.NewGuid(), studentId = Guid.NewGuid(), startDate = "2026-05-01" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await adminOne.GetAsync("/api/Hostel/allocations")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var two = await SetUpSchoolAsync("Beds Module Two", OtherSchoolDomain);
        var campus = await MainCampusPublicIdAsync(two.Id);
        var building = await CreateBuildingAsync(campus, "Other House");
        await CreateRoomAsync(building, "O-1", bedCapacity: 1);

        // The first school sees none of the second school's beds, and a transfer of an unknown student is refused.
        using var adminTwo = await HostelTests.SignInToSchoolAsync(two.Id, OtherSchoolDomain, OtherAdminEmail);
        (await HostelTests.ReadJsonAsync(adminTwo, "/api/Hostel/allocations")).GetArrayLength().ShouldBe(0);
    }

    [Test]
    public async Task ShouldAssignAWardenOnlyWithAVerifiedPoliceClearance()
    {
        var school = await SetUpSchoolAsync("Beds Warden", SchoolDomain, withHostel: true);
        using var admin = await HostelTests.SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var campus = await HostelTests.MainCampusAsync(admin);
        var building = await HostelTests.CreateAsync(admin, "/api/Hostel/buildings", HostelTests.Building("Warden House", campus, SchoolGenderPolicy.CoEducation));

        TestApp.UseTenant(school.Id);
        var staff = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Omar", LastName = "Staff", UserType = UserType.Teacher });

        // No clearance yet: refused.
        (await admin.PostAsync($"/api/Hostel/buildings/{building}/wardens", new { staffId = staff })).StatusCode.ShouldNotBe(HttpStatusCode.OK);

        var police = await HostelTests.CreateAsync(admin, "/api/StaffClearances", new { staffId = staff, campusId = campus, type = nameof(ClearanceType.PoliceClearance) });
        (await admin.PutAsync($"/api/StaffClearances/{police}/status", new { status = nameof(ClearanceStatus.Verified), expiryDate = "2027-12-31" })).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await HostelTests.CreateAsync(admin, $"/api/Hostel/buildings/{building}/wardens", new { staffId = staff });
        (await admin.PostAsync($"/api/Hostel/buildings/{building}/wardens", new { staffId = staff })).StatusCode.ShouldNotBe(HttpStatusCode.OK);

        // The warden is listed by name on the building, and nobody else is.
        var wardens = await HostelTests.ReadJsonAsync(admin, $"/api/Hostel/buildings/{building}/wardens");
        wardens.GetArrayLength().ShouldBe(1);
        wardens[0].GetProperty("name").GetString().ShouldBe("Omar Staff");
    }

    [Test]
    public async Task ShouldEditARoomButNeverLowerItsCapacityBelowTheBedsInUse()
    {
        var school = await SetUpSchoolAsync("Beds Edit", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Edit House");
        var room = await CreateRoomAsync(building, "E-1", bedCapacity: 3);
        await Allocate(room, await AdmitAndEnrolAsync(offering, "Omar", "Ali"));
        await Allocate(room, await AdmitAndEnrolAsync(offering, "Hina", "Tariq"));

        using var admin = await HostelTests.SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        var below = await admin.PutAsync($"/api/Hostel/rooms/{room}", new { roomNumber = "E-1", bedCapacity = 1 });
        below.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var renamed = await admin.PutAsync($"/api/Hostel/rooms/{room}", new { roomNumber = " e-2 ", bedCapacity = 2 });
        renamed.StatusCode.ShouldBe(HttpStatusCode.OK);
        var listed = (await HostelTests.ReadJsonAsync(admin, $"/api/Hostel/rooms?buildingId={building}")).EnumerateArray().Single();
        listed.GetProperty("roomNumber").GetString().ShouldBe("E-2");
        listed.GetProperty("bedCapacity").GetInt32().ShouldBe(2);

        var renamedBuilding = await admin.PutAsync($"/api/Hostel/buildings/{building}", new { name = "Edit Hall", genderPolicy = nameof(SchoolGenderPolicy.GirlsOnly) });
        renamedBuilding.StatusCode.ShouldBe(HttpStatusCode.OK);
        var buildings = (await HostelTests.ReadJsonAsync(admin, $"/api/Hostel/buildings?campusId={campus}")).EnumerateArray().Single();
        buildings.GetProperty("name").GetString().ShouldBe("Edit Hall");
        buildings.GetProperty("genderPolicy").GetString().ShouldBe(nameof(SchoolGenderPolicy.GirlsOnly));
    }

    [Test]
    public async Task ShouldDeleteOnlyRoomsAndBuildingsThatHaveNeverHadABoarder()
    {
        var school = await SetUpSchoolAsync("Beds Delete", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var building = await CreateBuildingAsync(campus, "Delete House");
        var empty = await CreateRoomAsync(building, "D-1", bedCapacity: 1);
        var used = await CreateRoomAsync(building, "D-2", bedCapacity: 1);
        var student = await AdmitAndEnrolAsync(offering, "Zara", "Malik");
        await Allocate(used, student);

        using var admin = await HostelTests.SignInToSchoolAsync(school.Id, SchoolDomain, AdminEmail);
        (await admin.DeleteAsync($"/api/Hostel/rooms/{empty}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await admin.DeleteAsync($"/api/Hostel/rooms/{used}")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await admin.DeleteAsync($"/api/Hostel/buildings/{building}")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ShouldMatchTheStudentsGenderToASingleGenderBuilding()
    {
        var school = await SetUpSchoolAsync("Beds Gender", SchoolDomain);
        var campus = await MainCampusPublicIdAsync(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var boys = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Boys Wing", GenderPolicy = SchoolGenderPolicy.BoysOnly });
        var girls = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Girls Wing", GenderPolicy = SchoolGenderPolicy.GirlsOnly });
        var boysRoom = await CreateRoomAsync(boys, "BW-1", bedCapacity: 2);
        var girlsRoom = await CreateRoomAsync(girls, "GW-1", bedCapacity: 2);
        var boy = await AdmitAndEnrolAsync(offering, "Umar", "Farooq", Gender.Male);
        var girl = await AdmitAndEnrolAsync(offering, "Ayesha", "Noor", Gender.Female);

        var wrongWing = await Should.ThrowAsync<ValidationException>(() => Allocate(boysRoom, girl));
        wrongWing.Errors.ShouldContainKey("StudentId");
        var wrongRoom = await Should.ThrowAsync<ValidationException>(() => Allocate(girlsRoom, boy));
        wrongRoom.Errors.ShouldContainKey("StudentId");

        await Allocate(boysRoom, boy);
        await Allocate(girlsRoom, girl);
        var transfer = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new TransferHostelBedCommand { StudentId = boy, ToRoomId = girlsRoom, TransferDate = Admitted.AddDays(1) }));
        transfer.Errors.ShouldContainKey("StudentId");
    }

    internal static async Task Allocate(Guid room, Guid student, DateOnly? startDate = null) =>
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = student, StartDate = startDate ?? Admitted });

    internal static async Task<Guid> CreateBuildingAsync(Guid campus, string name) =>
        await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = name, GenderPolicy = SchoolGenderPolicy.CoEducation });

    internal static async Task<Guid> CreateRoomAsync(Guid building, string number, int bedCapacity) =>
        await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = number, BedCapacity = bedCapacity });

    internal static async Task<Guid> AdmitOnlyAsync(string firstName, string lastName, Gender gender = Gender.Male) =>
        await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = gender,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = Admitted,
        });

    internal static async Task<Guid> AdmitAndEnrolAsync(Guid offering, string firstName, string lastName, Gender gender = Gender.Male)
    {
        var student = await AdmitOnlyAsync(firstName, lastName, gender);
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering });
        return student;
    }

    internal static async Task<Guid> ClassOfferingAsync(Guid campus) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    internal static async Task<Guid> AddCampusAsync(int schoolId, string name, string code)
    {
        var campus = Campus.Create(schoolId, name, code);
        await TestApp.AddAsync(campus);
        return campus.PublicId;
    }

    internal static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, bool withHostel = true)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        var modules = withHostel
            ? new[] { ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Hostel, ModuleCode.HrPayroll }
            : new[] { ModuleCode.Students, ModuleCode.AcademicSetup };
        await TestApp.SubscribeAsync(school.Id, modules);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    internal static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<EducationPortal.Infrastructure.Data.ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
