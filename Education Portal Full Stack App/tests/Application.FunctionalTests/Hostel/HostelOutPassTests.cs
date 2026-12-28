using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Hostel.Commands.AllocateHostelBed;
using EducationPortal.Application.Hostel.Commands.AuthorizeHostelOutPass;
using EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.CreateHostelRoom;
using EducationPortal.Application.Hostel.Commands.RequestHostelOutPass;
using EducationPortal.Application.Hostel.Commands.ReturnHostelOutPass;
using EducationPortal.Application.Hostel.Queries.GetHostelOutPasses;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Hostel;

/// <summary>
/// The out-passes of a boarder (EDP-72, EDP-89). A pass is requested for a boarder and a guardian who may collect them, authorized only
/// with the guardian's recorded consent and a fresh collection check (fail closed), and closed when the boarder is back. Another school
/// never sees or changes a pass, and a boarder without an open bed cannot leave on one.
/// </summary>
public class HostelOutPassTests : TestBase
{
    private const string SchoolDomain = "outpass-one.localhost";
    private const string OtherSchoolDomain = "outpass-two.localhost";

    [Test]
    public async Task ShouldRequestAndAuthorizeAPassForAGuardianWhoMayCollectTheBoarder()
    {
        var (school, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);

        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));
        var requested = await OutPassesAsync(campus);
        requested.Single().Status.ShouldBe(OutPassStatus.Requested);

        var authorized = await TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true });

        authorized.ShouldBe(pass);
        var row = (await OutPassesAsync(campus)).Single();
        row.Status.ShouldBe(OutPassStatus.Authorized);
        row.ConsentRecordedAt.ShouldNotBeNull();
        row.ReturnedAt.ShouldBeNull();
        var stored = await StoredPassAsync(school.Id, pass);
        stored.ConsentRecordedByAccountId.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldCloseAnAuthorizedPassWhenTheBoarderIsBack()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));
        await TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true });

        await TestApp.SendAsync<Guid>(new ReturnHostelOutPassCommand { OutPassId = pass });

        var row = (await OutPassesAsync(campus)).Single();
        row.Status.ShouldBe(OutPassStatus.Returned);
        row.ReturnedAt.ShouldNotBeNull();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new ReturnHostelOutPassCommand { OutPassId = pass }));
    }

    [Test]
    public async Task ShouldShowTheRoomAndFlagOnlyAnAuthorizedPassPastItsReturnTime()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var request = RequestCommand(campus, student, guardian) with { OutAt = DateTimeOffset.UtcNow.AddDays(-2), ExpectedReturnAt = DateTimeOffset.UtcNow.AddDays(-1) };
        var pass = await TestApp.SendAsync<Guid>(request);
        (await OutPassesAsync(campus)).Single().IsOverdue.ShouldBeFalse();

        await TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true });

        var row = (await OutPassesAsync(campus)).Single();
        row.IsOverdue.ShouldBeTrue();
        row.Room.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldRefuseARequestForAGuardianWithoutTheCollectionRight()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: false);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian)));
        (await OutPassesAsync(campus)).ShouldBeEmpty();
        var refusals = await RefusalsAsync(nameof(UserDetails), student);
        refusals.Count.ShouldBe(1);
        refusals[0].Outcome.ShouldBe(SecurityAuditOutcome.Failure);
    }

    [Test]
    public async Task ShouldFailClosedWhenTheCollectionRightIsRemovedBeforeAuthorization()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = guardian, StudentId = student, HasLegalCustody = true, CanCollectStudent = false, ReceivesFinancialNotices = true });

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true }));
        (await OutPassesAsync(campus)).Single().Status.ShouldBe(OutPassStatus.Requested);
        var refusals = await RefusalsAsync(nameof(HostelOutPass), pass);
        refusals.Count.ShouldBe(1);
        refusals[0].Outcome.ShouldBe(SecurityAuditOutcome.Failure);
    }

    [Test]
    public async Task ShouldRefuseAuthorizationWithoutTheGuardiansConsent()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = false }));
        (await OutPassesAsync(campus)).Single().Status.ShouldBe(OutPassStatus.Requested);
    }

    [Test]
    public async Task ShouldRefuseAPassForAStudentWhoHoldsNoBed()
    {
        var (school, campus) = await SetUpSchoolWithCampusAsync(SchoolDomain);
        var student = await AdmitAndEnrolAsync(await ClassOfferingAsync(campus), "Omar", "Rafiq");
        var guardian = await CreateGuardianAsync();
        await LinkAndAuthoriseAsync(guardian, student, canCollect: true);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian)));
    }

    [Test]
    public async Task ShouldKeepAnotherSchoolsPassesOut()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));

        var (_, otherCampus, _, _) = await SetUpBoarderAsync(OtherSchoolDomain, canCollect: true);
        (await OutPassesAsync(otherCampus)).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true }));
    }

    [Test]
    public async Task ShouldQueueOneInAppNoticeForAGuardianWithAnAccountWhenTheBoarderIsAuthorized()
    {
        var (school, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var account = await CreateAccountForGuardianAsync(school.Id, guardian, "guardian@outpass-notice.localhost");
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));

        await TestApp.SendAsync<Guid>(new AuthorizeHostelOutPassCommand { OutPassId = pass, ConsentGiven = true });

        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notices = await context.OutboxMessages
            .Where(m => m.RecipientAccountId == account && m.Channel == OutboxChannel.InApp && m.SourceKey == $"hostel-outpass:{pass}:authorized")
            .ToListAsync();
        notices.Count.ShouldBe(1);
    }

    [Test]
    public async Task ShouldPurgeThePassesOnceTwelveMonthsHavePassedSinceTheBoarderLeft()
    {
        var leftOn = DateOnly.FromDateTime(DateTime.UtcNow);
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));
        await TestApp.SendAsync(new ChangeStudentStatusCommand { StudentId = student, Status = StudentStatus.Withdrawn, Reason = "Moved away", EffectiveDate = leftOn });

        (await PurgeAsync(leftOn.AddMonths(12).AddDays(-1))).ShouldBe(0);
        (await PassStoredAsync(pass)).ShouldBeTrue();

        (await PurgeAsync(leftOn.AddMonths(12))).ShouldBe(1);
        (await PassStoredAsync(pass)).ShouldBeFalse();
    }

    [Test]
    public async Task ShouldKeepThePassesOfABoarderWhoIsStillEnrolled()
    {
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian));

        (await PurgeAsync(DateOnly.FromDateTime(DateTime.UtcNow).AddYears(5))).ShouldBe(0);
        (await PassStoredAsync(pass)).ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRecordThePurgeWithoutTheReasonText()
    {
        var leftOn = DateOnly.FromDateTime(DateTime.UtcNow);
        var (_, campus, student, guardian) = await SetUpBoarderAsync(SchoolDomain, canCollect: true);
        var pass = await TestApp.SendAsync<Guid>(RequestCommand(campus, student, guardian) with { Reason = "Private reason text" });
        await TestApp.SendAsync(new ChangeStudentStatusCommand { StudentId = student, Status = StudentStatus.TransferredOut, Reason = "Moved school", EffectiveDate = leftOn });

        (await PurgeAsync(leftOn.AddMonths(12))).ShouldBe(1);

        var removal = await RemovalAuditAsync(pass);
        removal.Changes.ShouldNotContain("Private reason text");
    }

    private static Task<int> PurgeAsync(DateOnly today) =>
        HostelOutPassRetentionJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, today, HostelOutPassRetentionOptions.DefaultRetentionMonths, CancellationToken.None);

    private static async Task<bool> PassStoredAsync(Guid pass)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.HostelOutPasses.AnyAsync(p => p.PublicId == pass);
    }

    private static async Task<ChangeAuditEntry> RemovalAuditAsync(Guid pass)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ChangeAuditEntries.AsNoTracking()
            .SingleAsync(e => e.EntityType == nameof(HostelOutPass) && e.EntityId == pass && e.Action == ChangeAuditAction.Removed);
    }

    /// <summary>The refused-attempt audit events for one target, read without the tenant filter's help: only the master may read every school's rows.</summary>
    private static async Task<List<SecurityAuditEvent>> RefusalsAsync(string targetType, Guid targetId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.EventType == SecurityAuditEventType.HostelOutPassRefused && e.TargetType == targetType && e.TargetId == targetId.ToString())
            .ToListAsync();
    }

    private static RequestHostelOutPassCommand RequestCommand(Guid campus, Guid student, Guid guardian) => new()
    {
        CampusId = campus,
        StudentId = student,
        GuardianId = guardian,
        Reason = "Family visit",
        OutAt = DateTimeOffset.UtcNow.AddHours(1),
        ExpectedReturnAt = DateTimeOffset.UtcNow.AddHours(5),
    };

    private static async Task<IReadOnlyList<HostelOutPassDto>> OutPassesAsync(Guid campus) =>
        await TestApp.SendAsync<IReadOnlyList<HostelOutPassDto>>(new GetHostelOutPassesQuery { CampusId = campus });

    private static async Task<(EntityIds School, Guid Campus, Guid Student, Guid Guardian)> SetUpBoarderAsync(string domain, bool canCollect)
    {
        var (school, campus) = await SetUpSchoolWithCampusAsync(domain);
        var student = await AdmitAndEnrolAsync(await ClassOfferingAsync(campus), "Ali", "Khan");
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "House A", GenderPolicy = SchoolGenderPolicy.CoEducation });
        var room = await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = "A-1", BedCapacity = 2 });
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = student, StartDate = new DateOnly(2026, 4, 1) });

        var guardian = await CreateGuardianAsync();
        await LinkAndAuthoriseAsync(guardian, student, canCollect);
        return (school, campus, student, guardian);
    }

    private static async Task LinkAndAuthoriseAsync(Guid guardian, Guid student, bool canCollect)
    {
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = guardian, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = guardian, StudentId = student, HasLegalCustody = true, CanCollectStudent = canCollect, ReceivesFinancialNotices = true });
    }

    private static async Task<string> CreateAccountForGuardianAsync(int schoolId, Guid person, string email)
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

    private static async Task<Guid> CreateGuardianAsync() =>
        await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent });

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolWithCampusAsync(string domain)
    {
        var school = await TestApp.AddSchoolAsync("Out Pass School", domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Hostel]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return (school, await MainCampusPublicIdAsync(school.Id));
    }

    private static async Task<Guid> AdmitAndEnrolAsync(Guid offering, string firstName, string lastName)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Male,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = new DateOnly(2026, 4, 1),
        });
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering });
        return student;
    }

    private static async Task<Guid> ClassOfferingAsync(Guid campus) =>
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

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task<HostelOutPass> StoredPassAsync(int schoolId, Guid pass)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.HostelOutPasses.AsNoTracking().SingleAsync(p => p.SchoolId == schoolId && p.PublicId == pass);
    }
}
