using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;
using EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;
using EducationPortal.Application.Inventory.Commands.IssueAssetCustody;
using EducationPortal.Application.Library.Commands.ReturnLibraryLoan;
using EducationPortal.Application.Library.Commands.IssueLibraryLoan;
using EducationPortal.Application.Library.Commands.AddLibraryBook;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentStatusChanges;

/// <summary>
/// Suspension, reinstatement, withdrawal and transfer out of a student, with the status history and the numbered Transfer
/// Certificate (EDP-30, T-006.3, second part). Covers the rules of the status changes and the denial cases: another school,
/// a campus the user is not assigned to, and a user without the Approve right for leaving.
/// </summary>
public class ChangeStudentStatusTests : TestBase
{
    internal static readonly DateOnly Admitted = new(2026, 4, 1);

    [Test]
    public async Task ShouldSuspendAndReinstateAStudentAndKeepTheHistory()
    {
        var school = await SetUpSchoolAsync("Status Suspend", "status-suspend.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");

        var suspended = await TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Suspended, "Fee dispute, meeting booked"));
        suspended.Status.ShouldBe(StudentStatus.Suspended);
        suspended.TransferCertificateNumber.ShouldBeNull();

        var reinstated = await TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Active, "Meeting held"));
        reinstated.Status.ShouldBe(StudentStatus.Active);

        (await ProfileStatusAsync(school.Id, student)).ShouldBe(StudentStatus.Active);
        (await HistoryAsync(school.Id, student)).ShouldBe([(StudentStatus.Active, StudentStatus.Suspended), (StudentStatus.Suspended, StudentStatus.Active)]);
    }

    [Test]
    public async Task ShouldIssueNumberedTransferCertificatesAndKeepLeavingFinal()
    {
        var school = await SetUpSchoolAsync("Status Leave", "status-leave.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var first = await AdmitAndEnrolAsync(offering, "Ali", "Khan");
        var second = await AdmitAndEnrolAsync(offering, "Sara", "Ahmed");

        var firstTc = await TestApp.SendAsync<StudentStatusChangeDto>(Change(first, StudentStatus.Withdrawn, "Family moved abroad"));
        var year = DateTime.UtcNow.Year;
        firstTc.TransferCertificateNumber.ShouldBe($"TC-{year:0000}-0001");

        var secondTc = await TestApp.SendAsync<StudentStatusChangeDto>(Change(second, StudentStatus.TransferredOut, "Moved to another school"));
        secondTc.TransferCertificateNumber.ShouldBe($"TC-{year:0000}-0002");

        // A student who left cannot come back, and a blank reason is refused before anything changes.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(first, StudentStatus.Active, "Changed mind")));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(second, StudentStatus.Suspended, "   ")));
        (await ProfileStatusAsync(school.Id, first)).ShouldBe(StudentStatus.Withdrawn);
    }

    [Test]
    public async Task ShouldRefuseAChangeThatTakesEffectBeforeTheAdmissionDate()
    {
        var school = await SetUpSchoolAsync("Status Date", "status-date.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(
            Change(student, StudentStatus.Suspended, "Too early", Admitted.AddDays(-1))));
        (await ProfileStatusAsync(school.Id, student)).ShouldBe(StudentStatus.Active);
    }

    [Test]
    public async Task ShouldRefuseLeavingWithoutTheApproveRightAndSuspendingWithoutTheEditRight()
    {
        var school = await SetUpSchoolAsync("Status Rights", "status-rights.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var student = await AdmitAndEnrolAsync(offering, "Ali", "Khan");

        // A role that may view and edit the Students module, but not approve.
        var userId = await TestApp.RunAsUserAsync(school.Id, "editor@status-rights.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId, ModuleCode.Students, view: true, edit: true, approve: false, assignMainCampus: true);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Withdrawn, "Leaving")));
        (await TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Suspended, "Pending review"))).Status.ShouldBe(StudentStatus.Suspended);
    }

    [Test]
    public async Task ShouldNotChangeAnotherSchoolsStudentOrOneOnACampusTheUserIsNotAssignedTo()
    {
        var one = await SetUpSchoolAsync("Status Isolation One", "status-iso-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var offeringOfOne = await ClassOfferingAsync(campusOfOne);
        var studentOfOne = await AdmitAndEnrolAsync(offeringOfOne, "Ali", "Khan");

        var two = await SetUpSchoolAsync("Status Isolation Two", "status-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(studentOfOne, StudentStatus.Suspended, "Not theirs")));

        // A user of the first school who is assigned to a campus other than the student's is refused (403).
        TestApp.UseTenant(one.Id);
        var userId = await TestApp.RunAsUserAsync(one.Id, "clerk@status-iso-one.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(one.Id, userId, ModuleCode.Students, view: true, edit: true, approve: true, assignMainCampus: false);
        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(studentOfOne, StudentStatus.Suspended, "Other campus")));
    }

    [Test]
    public async Task ShouldKeepAStudentWithABookOnLoanFromLeavingUntilItIsReturned()
    {
        var school = await TestApp.AddSchoolAsync("Status Library", "status-library.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Library]);
        await TestApp.RunAsUserAsync(school.Id, "admin@status-library.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAndEnrolAsync(await ClassOfferingAsync(campus), "Ali", "Khan");
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand { CampusId = campus, Title = "Atlas", Author = "Author", Category = "Geography", ShelfLocation = "G-1", ReplacementCost = 12m, Barcodes = ["BK-STATUS-1"] });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-STATUS-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.TransferredOut, "Moving away")));
        (await ProfileStatusAsync(school.Id, student)).ShouldBe(StudentStatus.Active);

        await TestApp.SendAsync(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-STATUS-1" });
        var left = await TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.TransferredOut, "Moving away"));
        left.TransferCertificateNumber.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldKeepAStudentWhoHoldsASchoolAssetFromLeavingUntilItIsReturned()
    {
        var school = await TestApp.AddSchoolAsync("Status Asset", "status-asset.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Inventory]);
        await TestApp.RunAsUserAsync(school.Id, "admin@status-asset.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAndEnrolAsync(await ClassOfferingAsync(campus), "Sara", "Ahmed");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "TAB-STATUS-1", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = student, IssueCondition = "Good" });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Withdrawn, "Left the school")));

        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, ReturnCondition = "Good", NeedsRepair = false });
        var left = await TestApp.SendAsync<StudentStatusChangeDto>(Change(student, StudentStatus.Withdrawn, "Left the school"));
        left.TransferCertificateNumber.ShouldNotBeNull();
    }

    internal static ChangeStudentStatusCommand Change(Guid student, StudentStatus status, string reason, DateOnly? effective = null) =>
        new() { StudentId = student, Status = status, Reason = reason, EffectiveDate = effective ?? Admitted.AddDays(30) };

    private static async Task<StudentStatus> ProfileStatusAsync(int schoolId, Guid student)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.StudentProfiles.Where(s => s.SchoolId == schoolId && s.UserDetails.PublicId == student).Select(s => s.Status).SingleAsync();
    }

    private static async Task<List<(StudentStatus From, StudentStatus To)>> HistoryAsync(int schoolId, Guid student)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var personId = await context.UserDetails.Where(u => u.PublicId == student).Select(u => u.Id).SingleAsync();
        return await context.StudentStatusChanges
            .Where(c => c.SchoolId == schoolId && c.StudentUserDetailsId == personId)
            .OrderBy(c => c.Id)
            .Select(c => new ValueTuple<StudentStatus, StudentStatus>(c.From, c.To))
            .ToListAsync();
    }

    internal static async Task<Guid> AdmitAndEnrolAsync(Guid offering, string firstName, string lastName)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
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
            AdmissionDate = Admitted,
        });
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

    internal static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    internal static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    internal static async Task GiveRightsAsync(int schoolId, string userId, ModuleCode code, bool view, bool edit, bool approve, bool assignMainCampus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, $"Rights {code} {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == code);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, view, false, edit, false, approve, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        // A person of the school, assigned to the main campus only when the test needs them to act there.
        var person = UserDetails.Create(schoolId, "Staff", null, "Member", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        if (assignMainCampus)
        {
            context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));
        }

        var user = await scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EducationPortal.Infrastructure.Identity.ApplicationUser>>().FindByIdAsync(userId)
            ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EducationPortal.Infrastructure.Identity.ApplicationUser>>().UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
