using EducationPortal.Application.Clubs.Commands.DecideClubJoinRequest;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using EducationPortal.Application.Clubs.Commands.RequestClubJoin;
using EducationPortal.Application.Clubs.Queries.GetAvailableClubs;
using EducationPortal.Application.Clubs.Queries.GetClubJoinRequests;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.FunctionalTests.StudentPortal;
using EducationPortal.Application.StudentPortal.Queries.GetMyClubs;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Clubs;

/// <summary>
/// A student's request to join a club and the coordinator's decision (EDP-17). A request needs the student on the club's campus, a
/// free seat when approved, and no second pending request. Another school's clubs are never reachable, and the Clubs module refuses it.
/// </summary>
public class ClubJoinRequestTests : TestBase
{
    private sealed record Setup(int SchoolId, int CampusRowId, Guid OfferingId, Guid ClubId, int ClubRowId, string AdminAccount, string StudentAccount, Guid StudentPublicId);

    [Test]
    public async Task ShouldRecordTheRequestAndPutTheStudentOnTheRosterWhenApproved()
    {
        var setUp = await SetUpAsync("Join Approve", "join-approve.localhost", seatCapacity: 30);
        AsStudent(setUp);
        await TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId });

        var available = await TestApp.SendAsync<IReadOnlyList<AvailableClubDto>>(new GetAvailableClubsQuery());
        available.ShouldHaveSingleItem().HasPendingRequest.ShouldBeTrue();

        AsAdministrator(setUp);
        var pending = await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery { ClubId = setUp.ClubId });
        var request = pending.ShouldHaveSingleItem();
        request.StudentId.ShouldBe(setUp.StudentPublicId);
        request.StudentName.ShouldBe("Ali Khan");

        await TestApp.SendAsync(new DecideClubJoinRequestCommand { RequestId = request.Id, Approve = true });

        (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).ShouldBeEmpty();
        AsStudent(setUp);
        (await TestApp.SendAsync<IReadOnlyList<AvailableClubDto>>(new GetAvailableClubsQuery())).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<MyClubDto>>(new GetMyClubsQuery())).ShouldHaveSingleItem().Id.ShouldBe(setUp.ClubId);
    }

    [Test]
    public async Task ShouldRefuseASecondPendingRequestAndARequestFromAMember()
    {
        var setUp = await SetUpAsync("Join Duplicate", "join-duplicate.localhost", seatCapacity: 30);
        AsStudent(setUp);
        await TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId }));

        AsAdministrator(setUp);
        var request = (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).Single();
        await TestApp.SendAsync(new DecideClubJoinRequestCommand { RequestId = request.Id, Approve = true });
        AsStudent(setUp);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId }));
    }

    [Test]
    public async Task ShouldRejectTheRequestWithoutAddingTheStudent()
    {
        var setUp = await SetUpAsync("Join Reject", "join-reject.localhost", seatCapacity: 30);
        AsStudent(setUp);
        await TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId });

        AsAdministrator(setUp);
        var request = (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).Single();
        await TestApp.SendAsync(new DecideClubJoinRequestCommand { RequestId = request.Id, Approve = false });

        (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new DecideClubJoinRequestCommand { RequestId = request.Id, Approve = true }));
        AsStudent(setUp);
        var available = await TestApp.SendAsync<IReadOnlyList<AvailableClubDto>>(new GetAvailableClubsQuery());
        available.ShouldHaveSingleItem().HasPendingRequest.ShouldBeFalse();
        (await TestApp.SendAsync<IReadOnlyList<MyClubDto>>(new GetMyClubsQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseApprovalWhenTheClubHasNoFreeSeat()
    {
        var setUp = await SetUpAsync("Join Full", "join-full.localhost", seatCapacity: 1);
        AsStudent(setUp);
        await TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId });

        await AddMembershipAsync(setUp.SchoolId, setUp.ClubRowId, await AddOtherStudentAsync(setUp));

        AsAdministrator(setUp);
        var request = (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).Single();
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new DecideClubJoinRequestCommand { RequestId = request.Id, Approve = true }));

        (await TestApp.SendAsync<IReadOnlyList<ClubJoinRequestDto>>(new GetClubJoinRequestsQuery())).ShouldHaveSingleItem();
    }

    [Test]
    public async Task ShouldRefuseARequestFromAStudentNotAssignedToTheClubsCampus()
    {
        var setUp = await SetUpAsync("Join Campus", "join-campus.localhost", seatCapacity: 30, assignCampus: false);
        AsStudent(setUp);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId }));
    }

    [Test]
    public async Task ShouldNeverLetAStudentRequestAClubOfAnotherSchool()
    {
        var mine = await SetUpAsync("Join Mine", "join-mine.localhost", seatCapacity: 30);
        var theirs = await SetUpAsync("Join Theirs", "join-theirs.localhost", seatCapacity: 30);

        AsStudent(mine);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RequestClubJoinCommand { ClubId = theirs.ClubId }));
    }

    [Test]
    public async Task ShouldRefuseTheRequestWhenTheClubsModuleIsOff()
    {
        var setUp = await SetUpAsync("Join No Module", "join-no-module.localhost", seatCapacity: 30, modules: [ModuleCode.Students, ModuleCode.AcademicSetup]);
        AsStudent(setUp);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new RequestClubJoinCommand { ClubId = setUp.ClubId }));
        refused.ModuleCode.ShouldBe(ModuleCode.Clubs);
    }

    /// <summary>A school with one club on its main campus and one student, Ali Khan, assigned to that campus (unless told not to).</summary>
    private static async Task<Setup> SetUpAsync(string name, string domain, int seatCapacity, bool assignCampus = true, ModuleCode[]? modules = null)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, modules ?? [ModuleCode.Clubs, ModuleCode.Students, ModuleCode.AcademicSetup]);
        TestApp.UseTenant(school.Id);
        var campusId = await TestApp.MainCampusIdAsync(school.Id);

        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        var club = Club.Create(school.Id, campusId, "Robotics", "Build and program robots.", seatCapacity);
        await TestApp.AddAsync(club);

        var adminAccount = await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.RunAsExistingUser(school.Id, adminAccount, [Roles.Administrator]);

        var studentPublicId = await StudentPortalFixtures.AdmitAndEnrolAsync("Ali", offering.PublicId);
        if (assignCampus)
        {
            await AssignCampusAsync(school.Id, studentPublicId, campusId);
        }

        var studentAccount = await StudentPortalFixtures.CreateStudentAccountAsync(school.Id, domain, "ali", studentPublicId);

        return new Setup(school.Id, campusId, offering.PublicId, club.PublicId, club.Id, adminAccount, studentAccount, studentPublicId);
    }

    /// <summary>Signs in as the student. Administrator rights give the student the Clubs view; the campus assignment is what is tested.</summary>
    private static void AsStudent(Setup setUp) => TestApp.RunAsExistingUser(setUp.SchoolId, setUp.StudentAccount, [Roles.Administrator]);

    private static void AsAdministrator(Setup setUp) => TestApp.RunAsExistingUser(setUp.SchoolId, setUp.AdminAccount, [Roles.Administrator]);

    private static async Task AssignCampusAsync(int schoolId, Guid studentPublicId, int campusId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var personId = await context.UserDetails.Where(u => u.PublicId == studentPublicId).Select(u => u.Id).SingleAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, personId, campusId));
        await context.SaveChangesAsync();
    }

    /// <summary>A second student on the campus, to take the seat. Returns the person's internal id.</summary>
    private static async Task<int> AddOtherStudentAsync(Setup setUp)
    {
        var other = await StudentPortalFixtures.AdmitAndEnrolAsync("Sara", setUp.OfferingId);
        await AssignCampusAsync(setUp.SchoolId, other, setUp.CampusRowId);
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(setUp.SchoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.UserDetails.Where(u => u.PublicId == other).Select(u => u.Id).SingleAsync();
    }

    private static async Task AddMembershipAsync(int schoolId, int clubRowId, int studentUserDetailsId)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.ClubMemberships.Add(ClubMembership.Create(schoolId, clubRowId, studentUserDetailsId));
        await context.SaveChangesAsync();
    }
}
