using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.Academics.Commands.PromoteStudents;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.AssignTeacherToSection;
using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.SetSectionRoster;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Parents.Commands.LinkStudent;
using EducationPortal.Application.Parents.Commands.SetGuardianAuthority;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentDirectory;

/// <summary>
/// The student directory and a student's overview (EDP-30, T-006.3, first part). Covers the listing, the search, the overview
/// with its enrolments, and the denial cases: another school, the Students module off, and a user with no campus assigned.
/// Withdrawal and the Transfer Certificate are not in this part.
/// </summary>
public class StudentDirectoryTests : TestBase
{
    [Test]
    public async Task ShouldListEnrolledStudentsOnTheCampusAndFindThemByName()
    {
        var school = await SetUpSchoolAsync("Directory One", "directory-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        await EnrolAsync(ali, await ClassOfferingAsync(campus));

        var all = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        all.Select(s => s.Id).ShouldBe([ali]);
        all.Single().ClassApplied.ShouldBe("Class 1");

        var byName = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { Search = "KHA" });
        byName.Select(s => s.Id).ShouldBe([ali]);

        // A student who is admitted but not enrolled in any class is not in the directory yet.
        sara.ShouldNotBe(Guid.Empty);
        all.ShouldNotContain(s => s.Id == sara);
    }

    [Test]
    public async Task ShouldShowOneStudentsOverviewWithTheirEnrolment()
    {
        var school = await SetUpSchoolAsync("Directory Overview", "directory-overview.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var offering = await ClassOfferingAsync(campus);
        await EnrolAsync(student, offering);

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));

        profile.FirstName.ShouldBe("Ali");
        profile.AdmissionDate.ShouldBe(DateOnly.FromDateTime(DateTime.UtcNow));
        profile.Enrolments.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.ClassOfferingId.ShouldBe(offering),
            e => e.CampusId.ShouldBe(campus),
            e => e.AcademicYear.ShouldBe("2026-27"));
    }

    [Test]
    public async Task ShouldNotShowOrListAnotherSchoolsStudent()
    {
        var two = await SetUpSchoolAsync("Directory Two", "directory-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var studentOfTwo = await AdmitAsync("Omar", "Farooq");
        await EnrolAsync(studentOfTwo, await ClassOfferingAsync(campusOfTwo));

        var one = await SetUpSchoolAsync("Directory Isolation", "directory-iso.localhost");
        TestApp.UseTenant(one.Id);

        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(studentOfTwo)));
    }

    [Test]
    public async Task ShouldRefuseTheDirectoryWhenTheStudentsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Directory Module Off", "directory-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@directory-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        // Students is a core module, on for every new school; the master switches it off for this test only.
        await SwitchModuleAsync(ModuleCode.Students, active: false);
        try
        {
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery()));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Students, active: true);
        }
    }

    [Test]
    public async Task ShouldRefuseTheDirectoryAndTheOverviewToAUserWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Directory No Right", "directory-no-right.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        await EnrolAsync(student, await ClassOfferingAsync(campus));

        // A signed-in person with no role: the Students View right is not held, so both reads are refused.
        await TestApp.RunAsUserAsync(school.Id, "clerk@directory-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student)));
    }

    [Test]
    public async Task ShouldShowOnlyTheStudentsOnCampusesTheUserIsAssignedTo()
    {
        var school = await SetUpSchoolAsync("Directory Campus", "directory-campus.localhost");
        var main = await MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdAsync(school.Id, "North");
        TestApp.UseTenant(school.Id);
        var onMain = await AdmitAsync("Sara", "Ahmed");
        await EnrolAsync(onMain, await ClassOfferingAsync(main));
        var onNorth = await AdmitAsync("Ali", "Khan");
        await EnrolAsync(onNorth, await ClassOfferingAsync(north));

        // A teacher whose role gives the Students View right on every campus, but who is assigned to the main campus only.
        var userId = await TestApp.RunAsUserAsync(school.Id, "teacher@directory-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveViewRightAndMainCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).Select(s => s.Id).ShouldBe([onMain]);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { CampusId = north }));
        (await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(onMain))).FirstName.ShouldBe("Sara");
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(onNorth)));
    }

    [Test]
    public async Task ShouldLetATeacherSeeAndOpenOnlyTheStudentsOnTheirOwnSectionRosters()
    {
        var school = await SetUpSchoolAsync("Directory Teacher", "directory-teacher.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await ClassOfferingAsync(campus);
        var onRoster = await AdmitAsync("Ali", "Khan");
        var offRoster = await AdmitAsync("Sara", "Ahmed");
        await EnrolAsync(onRoster, offering);
        await EnrolAsync(offRoster, offering);
        var teacher = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Omar", LastName = "Teacher", UserType = UserType.Teacher, Phone = "+15555550199" });
        var section = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offering, Name = "Grade 1 - A" });
        await TestApp.SendAsync(new AssignTeacherToSectionCommand { SectionId = section, TeacherId = teacher });
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = section, StudentIds = [onRoster] });

        var account = await CreateAccountForPersonAsync(school.Id, teacher, "omar@directory-teacher.localhost");
        await GiveTeacherStudentsViewAsync(school.Id, account);
        TestApp.RunAsExistingUser(school.Id, account, []);
        TestApp.UseTenant(school.Id);

        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).Select(s => s.Id).ShouldBe([onRoster]);
        (await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(onRoster))).FirstName.ShouldBe("Ali");
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(offRoster)));
    }

    [Test]
    public async Task ShouldFilterTheDirectoryByGradeAndBySection()
    {
        var school = await SetUpSchoolAsync("Directory Grade", "directory-grade.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var class1 = await ClassOfferingAsync(campus, ClassLevel.Class1);
        var class2 = await ClassOfferingAsync(campus, ClassLevel.Class2);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        await EnrolAsync(ali, class1);
        await EnrolAsync(sara, class2);
        var section = await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = class1, Name = "Class 1 - A" });
        await TestApp.SendAsync(new SetSectionRosterCommand { SectionId = section, StudentIds = [ali] });

        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { Grade = ClassLevel.Class2 }))
            .Select(s => s.Id).ShouldBe([sara]);
        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { SectionId = section }))
            .Select(s => s.Id).ShouldBe([ali]);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery { SectionId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldExportTheDirectoryAsCsvAndAuditTheExportWithoutNames()
    {
        var school = await SetUpSchoolAsync("Directory Export", "directory-export.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        await EnrolAsync(ali, await ClassOfferingAsync(campus));

        // The audit log is kept between tests, so count what this export adds.
        var before = (await AuditEventsAsync()).Count(e => e.Details == "rows=1");

        var export = await TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery());

        export.Rows.ShouldBe(1);
        export.Csv.ShouldStartWith("Student id,Admission number,First name,Middle name,Last name");
        export.Csv.ShouldContain(ali.ToString("D"));
        export.Csv.ShouldContain("Ali");
        (await AuditEventsAsync()).Count(e => e.Details == "rows=1").ShouldBe(before + 1);
        (await AuditEventsAsync()).ShouldAllBe(e => e.Details == null || !e.Details.Contains("Khan"));
    }

    [Test]
    public async Task ShouldRefuseTheExportWithTheViewRightOnly()
    {
        var school = await SetUpSchoolAsync("Export Denied", "export-denied.localhost");
        TestApp.UseTenant(school.Id);
        var person = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Vera", LastName = "Viewer", UserType = UserType.Teacher, Phone = "+15555550188" });
        var account = await CreateAccountForPersonAsync(school.Id, person, "vera@export-denied.localhost");
        await GiveViewRightAndMainCampusAsync(school.Id, account);
        TestApp.RunAsExistingUser(school.Id, account, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery()));
    }

    internal static async Task<List<SecurityAuditEvent>> AuditEventsAsync()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.EventType == SecurityAuditEventType.StudentDirectoryExported)
            .ToListAsync();
    }

    /// <summary>Gives a teacher's account the Students View right on every campus and the main campus, keeping its person link.</summary>
    internal static async Task GiveTeacherStudentsViewAsync(int schoolId, string accountId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, $"Teacher students viewer {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Students);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, accountId, role.Id));

        var user = await userManager.FindByIdAsync(accountId) ?? throw new InvalidOperationException("The account is missing.");
        context.UserCampuses.Add(UserCampus.Create(schoolId, user.UserDetailsId!.Value, campus.Id));
        await context.SaveChangesAsync();
    }

    internal static async Task<string> CreateAccountForPersonAsync(int schoolId, Guid person, string email)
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

    /// <summary>Gives the account the Students View and Edit rights, without Approve, on every campus, and assigns the main campus.</summary>
    internal static async Task GiveStudentsEditAsync(int schoolId, string accountId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, $"Student editor {Guid.NewGuid():N}");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Students);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, accountId, role.Id));

        var user = await userManager.FindByIdAsync(accountId) ?? throw new InvalidOperationException("The account is missing.");
        context.UserCampuses.Add(UserCampus.Create(schoolId, user.UserDetailsId!.Value, campus.Id));
        await context.SaveChangesAsync();
    }

    internal static async Task<Guid> CampusPublicIdAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Gives the account a role with the Students View right on every campus, makes it a person of the school and assigns the main campus only.</summary>
    internal static async Task GiveViewRightAndMainCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Teacher viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Students);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Campus", null, "Viewer", UserType.Staff, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    internal static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldShowTheHouseholdGuardiansAndStatusHistoryInTheOverview()
    {
        var school = await SetUpSchoolAsync("Directory Three Sixty", "directory-three-sixty.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        await EnrolAsync(student, await ClassOfferingAsync(campus));
        var parent = await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = "Hina", LastName = "Khan", UserType = UserType.Parent, Phone = "+15555550111" });
        await TestApp.SendAsync(new LinkStudentCommand { ParentId = parent, StudentId = student });
        await TestApp.SendAsync(new SetGuardianAuthorityCommand { ParentId = parent, StudentId = student, HasLegalCustody = true, ReceivesFinancialNotices = true });
        var family = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-360" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = family, StudentId = student, Reason = "Registration" });
        await TestApp.SendAsync(new ChangeStudentStatusCommand { StudentId = student, Status = StudentStatus.Suspended, Reason = "Fee dispute", EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow) });

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));

        profile.HouseholdCode.ShouldBe("HH-360");
        var guardian = profile.Guardians.ShouldHaveSingleItem();
        guardian.Name.ShouldBe("Hina Khan");
        guardian.HasLegalCustody.ShouldBeTrue();
        guardian.ReceivesFinancialNotices.ShouldBeTrue();
        guardian.CanCollectStudent.ShouldBeFalse();
        var change = profile.StatusHistory.ShouldHaveSingleItem();
        change.From.ShouldBe(StudentStatus.Active);
        change.To.ShouldBe(StudentStatus.Suspended);
        change.Reason.ShouldBe("Fee dispute");
    }

    [Test]
    public async Task ShouldShowTheEnrolmentHistoryWithTheClassAPromotedStudentContinuedFrom()
    {
        // The promotion needs the Exams module too, so this school is subscribed to all three in one subscription.
        var school = await TestApp.AddSchoolAsync("Directory History", "directory-history.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Exams]);
        await TestApp.RunAsUserAsync(school.Id, "admin@directory-history.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await AdmitAsync("Ali", "Khan");
        var lastYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2025-26");
        await EnrolAsync(student, lastYear);
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2026-27");
        await TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = lastYear,
            PromoteToClassOfferingId = thisYear,
            Decisions = [new PromotionDecisionItem { StudentId = student, Decision = PromotionDecision.Promote }],
        });

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));

        profile.Enrolments.Count.ShouldBe(2);
        profile.Enrolments[0].ShouldSatisfyAllConditions(
            e => e.AcademicYear.ShouldBe("2026-27"),
            e => e.Level.ShouldBe(ClassLevel.Class2),
            e => e.Status.ShouldBe(EnrolmentStatus.Active),
            e => e.PreviousLevel.ShouldBe(ClassLevel.Class1),
            e => e.PreviousAcademicYear.ShouldBe("2025-26"));
        profile.Enrolments[1].ShouldSatisfyAllConditions(
            e => e.AcademicYear.ShouldBe("2025-26"),
            e => e.Status.ShouldBe(EnrolmentStatus.Completed),
            e => e.PreviousLevel.ShouldBeNull(),
            e => e.PreviousAcademicYear.ShouldBeNull());
    }

    [Test]
    public async Task ShouldShowTheDocumentsOfTheAdmissionWithTheMissingOnesMarked()
    {
        var school = await TestApp.AddSchoolAsync("Directory Documents", "directory-documents.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, "admin@directory-documents.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var birth = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        var report = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Transfer certificate", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(new CreateAdmissionEnquiryCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            Channel = EnquiryChannel.Phone,
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
            ChildName = "Sara Ali",
            ParentName = "Test Parent",
            Phone = "+923001112233",
        });
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = birth });
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = report });
        var student = await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = await ClassOfferingAsync(campus),
            FirstName = "Sara",
            LastName = "Ali",
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            GuardianPhone = "+923001112233",
            ProvisionalUntil = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30),
        });

        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(student));

        profile.Documents.Count.ShouldBe(3);
        profile.Documents[0].ShouldSatisfyAllConditions(d => d.Name.ShouldBe("Birth certificate"), d => d.IsCritical.ShouldBeTrue(), d => d.ReceivedAt.ShouldNotBeNull());
        profile.Documents[1].ShouldSatisfyAllConditions(d => d.Name.ShouldBe("Previous school report"), d => d.ReceivedAt.ShouldNotBeNull());
        profile.Documents[2].ShouldSatisfyAllConditions(d => d.Name.ShouldBe("Transfer certificate"), d => d.ReceivedAt.ShouldBeNull());
    }

    internal static async Task<Guid> AdmitAsync(string firstName, string lastName) =>
        await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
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
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });

    internal static async Task EnrolAsync(Guid student, Guid classOffering) =>
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOffering });

    internal static async Task<Guid> ClassOfferingAsync(Guid campus, ClassLevel level = ClassLevel.Class1, string academicYear = "2026-27") =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = level,
            AcademicYear = academicYear,
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    /// <summary>A school with the Students and Academic setup modules and an administrator who may act on every campus.</summary>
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
}
