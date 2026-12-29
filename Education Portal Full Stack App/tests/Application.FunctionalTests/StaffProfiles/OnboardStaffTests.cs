using EducationPortal.Application.StaffProfiles.Queries.GetStaffPhoto;
using EducationPortal.Application.StaffProfiles.Commands.DeleteStaffPhoto;
using EducationPortal.Application.StaffProfiles.Commands.UploadStaffPhoto;
using EducationPortal.Application.StaffProfiles.Commands.UpdateStaffProfile;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.DecideLeave;
using EducationPortal.Application.HrPayroll.Commands.ApplyLeave;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfiles;
using EducationPortal.Application.Users.Commands.CreateUserDetails;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StaffProfiles;

/// <summary>
/// Onboarding staff on one track and the staff directory (EDP-52). A profile holds the teaching or the non-teaching fields,
/// never both; the person must be an adult staff member with no profile yet; the employee code comes from the campus. The
/// other school's people are not found, a campus the user is not assigned to is refused, and the HR &amp; Payroll module must
/// be on.
/// </summary>
public class OnboardStaffTests : TestBase
{
    private static readonly DateOnly Dob = new(1990, 5, 1);
    private static readonly DateOnly Joining = new(2026, 8, 1);

    [Test]
    public async Task ShouldOnboardATeacherOnTheTeachingTrackWithACampusCode()
    {
        var school = await SetUpSchoolAsync("Teaching Track", "teaching-track.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, campusCode) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Hina", "Khan", UserType.Teacher);

        var id = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.Track.ShouldBe(StaffTrack.Teaching);
        profile.PersonId.ShouldBe(teacher);
        profile.EmployeeCode.ShouldBe($"EMP-{campusCode}-0001");
        profile.HighestQualification.ShouldBe("MSc Mathematics");
        profile.MaxWeeklyPeriods.ShouldBe(24);
        profile.SubstituteEligible.ShouldBe(true);
        profile.Department.ShouldBeNull();
        profile.Designation.ShouldBeNull();
        profile.ShiftRoster.ShouldBeNull();
    }

    [Test]
    public async Task ShouldOnboardNonTeachingStaffWithDepartmentAndShift()
    {
        var school = await SetUpSchoolAsync("Non Teaching", "non-teaching.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var clerk = await AddPersonAsync("Ali", "Raza", UserType.Staff);

        var id = await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = clerk,
            CampusId = campusId,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = Dob,
            JoiningDate = Joining,
            Department = NonTeachingDepartment.Accounts,
            Designation = "Accounts Clerk",
            ShiftRoster = ShiftRoster.Morning,
        });

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.Track.ShouldBe(StaffTrack.NonTeaching);
        profile.Department.ShouldBe(NonTeachingDepartment.Accounts);
        profile.Designation.ShouldBe("Accounts Clerk");
        profile.ShiftRoster.ShouldBe(ShiftRoster.Morning);
        profile.HighestQualification.ShouldBeNull();
        profile.MaxWeeklyPeriods.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAProfileThatMixesTheTwoTracks()
    {
        var school = await SetUpSchoolAsync("Mixed Tracks", "mixed-tracks.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Sara", "Ahmed", UserType.Teacher);

        var command = TeachingCommand(teacher, campusId) with { Department = NonTeachingDepartment.Admin };
        var refused = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(command));

        refused.Errors.ShouldContainKey(nameof(OnboardStaffCommand.Department));
    }

    [Test]
    public async Task ShouldRefuseAStaffMemberUnder18()
    {
        var school = await SetUpSchoolAsync("Too Young", "too-young.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var person = await AddPersonAsync("Zain", "Malik", UserType.Teacher);

        var command = TeachingCommand(person, campusId) with { DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-17) };
        var refused = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(command));

        refused.Errors.ShouldContainKey(nameof(OnboardStaffCommand.DateOfBirth));
    }

    [Test]
    public async Task ShouldRefuseASecondProfileForTheSamePerson()
    {
        var school = await SetUpSchoolAsync("Twice", "twice.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Mariam", "Iqbal", UserType.Teacher);
        await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var refused = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId)));

        refused.Errors.ShouldContainKey(nameof(OnboardStaffCommand.UserDetailsId));
    }

    [Test]
    public async Task ShouldRefuseAStudentAsStaff()
    {
        var school = await SetUpSchoolAsync("Student Not Staff", "student-not-staff.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var student = await AddPersonAsync("Omar", "Farooq", UserType.Student);

        var refused = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(TeachingCommand(student, campusId)));

        refused.Errors.ShouldContainKey(nameof(OnboardStaffCommand.UserDetailsId));
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsPerson()
    {
        var school = await SetUpSchoolAsync("Own School", "own-school.localhost");
        var other = await SetUpSchoolAsync("Other School", "other-school.localhost");
        TestApp.UseTenant(other.Id);
        var outsider = await AddPersonAsync("Yusuf", "Tariq", UserType.Teacher);
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(TeachingCommand(outsider, campusId)));
    }

    [Test]
    public async Task ShouldRefuseAStaffMemberOfACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Campus Denial", "campus-denial.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Bilal", "Hassan", UserType.Teacher);

        // The clerk has the right on every campus but is assigned to none; the clerk signs in last.
        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@campus-denial.local", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        // The role gives Create on every campus, but the user is assigned to none: the campus is refused.
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId)));
    }

    [Test]
    public async Task ShouldRefuseTheDirectoryWhenTheHrPayrollModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Module Off", "module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await SwitchModuleAsync(ModuleCode.HrPayroll, active: false);
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<StaffProfileListItemDto>>(new GetStaffProfilesQuery()));

        refused.ModuleCode.ShouldBe(ModuleCode.HrPayroll);
    }

    [Test]
    public async Task ShouldListEachStaffMemberWithThePersonIdThatEnquiryOfficersUse()
    {
        var school = await SetUpSchoolAsync("Staff Person Id", "staff-person-id.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var person = await AddPersonAsync("Hina", "Zafar", UserType.Teacher);
        await TestApp.SendAsync<Guid>(TeachingCommand(person, campusId));

        var listed = await TestApp.SendAsync<IReadOnlyList<StaffProfileListItemDto>>(new GetStaffProfilesQuery());

        listed.Single().PersonId.ShouldBe(person);
    }

    [Test]
    public async Task ShouldListTheDirectoryFilteredByTrack()
    {
        var school = await SetUpSchoolAsync("Directory", "directory.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Hina", "Zafar", UserType.Teacher), campusId));
        await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = await AddPersonAsync("Asad", "Mehmood", UserType.Staff),
            CampusId = campusId,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Contractual,
            DateOfBirth = Dob,
            JoiningDate = Joining,
            Department = NonTeachingDepartment.Security,
            Designation = "Guard",
            ShiftRoster = ShiftRoster.Night,
        });

        var teaching = await TestApp.SendAsync<IReadOnlyList<StaffProfileListItemDto>>(new GetStaffProfilesQuery { Track = StaffTrack.Teaching });
        teaching.Select(s => s.FirstName).ShouldBe(["Hina"]);

        var all = await TestApp.SendAsync<IReadOnlyList<StaffProfileListItemDto>>(new GetStaffProfilesQuery());
        all.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldShowEachStaffMembersStatusAndComplianceInTheDirectory()
    {
        var school = await SetUpSchoolAsync("Directory Standing", "directory-standing.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var onLeave = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var pending = await AddPersonAsync("Sara", "Malik", UserType.Teacher);
        await TestApp.SendAsync<Guid>(TeachingCommand(onLeave, campusId));
        await TestApp.SendAsync<Guid>(TeachingCommand(pending, campusId));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var leave = await TestApp.SendAsync<Guid>(new ApplyLeaveCommand { StaffId = onLeave, CampusId = campusId, Type = LeaveType.Casual, StartDate = today, EndDate = today.AddDays(1), Reason = "Family matter." });
        await TestApp.SendAsync(new DecideLeaveCommand { LeaveId = leave, Approve = true });
        await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = pending, CampusId = campusId, Type = ClearanceType.TeachingPermit });

        var listed = await TestApp.SendAsync<IReadOnlyList<StaffProfileListItemDto>>(new GetStaffProfilesQuery());

        var away = listed.Single(s => s.PersonId == onLeave);
        away.Status.ShouldBe(StaffEmploymentStatus.OnLeave);
        away.Compliance.ShouldBe(StaffComplianceStatus.NotRecorded);
        away.CampusId.ShouldBe(campusId);
        var present = listed.Single(s => s.PersonId == pending);
        present.Status.ShouldBe(StaffEmploymentStatus.Active);
        present.Compliance.ShouldBe(StaffComplianceStatus.Pending);
    }

    [Test]
    public async Task ShouldEditAProfileAndRefuseTheOtherTrackAndAYoungBirthDate()
    {
        var school = await SetUpSchoolAsync("Edit Profile", "edit-profile.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var id = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        var edit = new UpdateStaffProfileCommand
        {
            Id = id,
            Track = StaffTrack.Teaching,
            ContractType = StaffContractType.Contractual,
            DateOfBirth = Dob,
            JoiningDate = Joining,
            HighestQualification = "PhD Physics",
            MaxWeeklyPeriods = 45,
            SubstituteEligible = false,
            SubjectSpecialisations = [TeachingSubject.Physics],
        };

        await TestApp.SendAsync(edit);

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.ContractType.ShouldBe(StaffContractType.Contractual);
        profile.HighestQualification.ShouldBe("PhD Physics");
        profile.MaxWeeklyPeriods.ShouldBe(45);
        profile.SubjectSpecialisations.ShouldBe([TeachingSubject.Physics]);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(edit with { MaxWeeklyPeriods = 46 }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(edit with { DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-17) }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(edit with
        {
            Track = StaffTrack.NonTeaching,
            HighestQualification = null,
            MaxWeeklyPeriods = null,
            SubstituteEligible = null,
            SubjectSpecialisations = null,
            Department = NonTeachingDepartment.It,
            Designation = "Technician",
            ShiftRoster = ShiftRoster.Night,
        }));
    }

    [Test]
    public async Task ShouldRefuseEditingAProfileWithoutTheRightOrFromAnotherSchool()
    {
        var school = await SetUpSchoolAsync("Edit Denied", "edit-denied.localhost");
        var other = await SetUpSchoolAsync("Edit Other", "edit-other.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Sara", "Malik", UserType.Teacher);
        var id = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        var edit = new UpdateStaffProfileCommand
        {
            Id = id,
            Track = StaffTrack.Teaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = Dob,
            JoiningDate = Joining,
            HighestQualification = "MA",
            MaxWeeklyPeriods = 10,
            SubstituteEligible = true,
        };

        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(edit));

        await TestApp.RunAsUserAsync(school.Id, "nobody@edit-denied.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(edit));
    }

    [Test]
    public async Task ShouldKeepTheBiometricPinUniqueAndCertificationsForTeachersOnly()
    {
        var school = await SetUpSchoolAsync("Biometric", "biometric.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var first = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var second = await AddPersonAsync("Omar", "Ali", UserType.Teacher);
        var id = await TestApp.SendAsync<Guid>(TeachingCommand(first, campusId) with { BiometricPin = " 1001 ", Certifications = "B.Ed" });

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.BiometricPin.ShouldBe("1001");
        profile.Certifications.ShouldBe("B.Ed");
        profile.HomeroomSections.ShouldBeEmpty();

        var duplicate = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(TeachingCommand(second, campusId) with { BiometricPin = "1001" }));
        duplicate.Errors.ShouldContainKey("BiometricPin");
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(TeachingCommand(second, campusId) with { BiometricPin = "12a" }));
    }

    [Test]
    public async Task ShouldSetReplaceAndRemoveAStaffPhotoAndRefuseOtherFilesAndOtherSchools()
    {
        var school = await SetUpSchoolAsync("Photos", "staff-photos.localhost");
        var other = await SetUpSchoolAsync("Photos Other", "staff-photos-other.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var id = await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Hina", "Khan", UserType.Teacher), campusId));
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        await TestApp.SendAsync(new UploadStaffPhotoCommand { Id = id, Content = png });
        var first = (await TestApp.SendAsync<StaffPhotoContent?>(new GetStaffPhotoQuery { Id = id })).ShouldNotBeNull();
        first.ContentType.ShouldBe("image/png");
        await TestApp.SendAsync(new UploadStaffPhotoCommand { Id = id, Content = [.. png, 4] });
        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.PhotoVersion.ShouldNotBeNull();
        profile.PhotoVersion.ShouldNotBe(first.Version);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new UploadStaffPhotoCommand { Id = id, Content = [1, 2, 3] }));

        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StaffPhotoContent?>(new GetStaffPhotoQuery { Id = id }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DeleteStaffPhotoCommand { Id = id }));

        await TestApp.RunAsUserAsync(school.Id, "nobody@staff-photos.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new DeleteStaffPhotoCommand { Id = id }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StaffPhotoContent?>(new GetStaffPhotoQuery { Id = id }));
    }

    private static OnboardStaffCommand TeachingCommand(Guid person, Guid campusId) => new()
    {
        UserDetailsId = person,
        CampusId = campusId,
        Track = StaffTrack.Teaching,
        ContractType = StaffContractType.Permanent,
        DateOfBirth = Dob,
        JoiningDate = Joining,
        HighestQualification = "MSc Mathematics",
        MaxWeeklyPeriods = 24,
        SubstituteEligible = true,
    };

    private static async Task<Guid> AddPersonAsync(string firstName, string lastName, UserType type) =>
        await TestApp.SendAsync<Guid>(new CreateUserDetailsCommand { FirstName = firstName, LastName = lastName, UserType = type });

    private static async Task<(Guid PublicId, string Code)> MainCampusAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        return (campus.PublicId, campus.Code);
    }

    /// <summary>A role with the HR &amp; Payroll rights on every campus, but no campus assignment for the user.</summary>
    private static async Task GiveRightsAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var role = SchoolRole.Create(schoolId, "HR Officer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.HrPayroll);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, true, true, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));
        await context.SaveChangesAsync();
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }

    /// <summary>A school with the HR &amp; Payroll and Staff modules and an administrator.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll, ModuleCode.Staff]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    [Test]
    public async Task ShouldStoreTheEligibleGradeLevelsOfATeacher()
    {
        var school = await SetUpSchoolAsync("Teacher Grades", "teacher-grades.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Sana", "Malik", UserType.Teacher);

        var command = TeachingCommand(teacher, campusId) with
        {
            EligibleGradeLevels = [ClassLevel.Prep, ClassLevel.Class1, ClassLevel.Prep],
        };
        var id = await TestApp.SendAsync<Guid>(command);

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.EligibleGradeLevels.ShouldBe([ClassLevel.Prep, ClassLevel.Class1]);
    }

    [Test]
    public async Task ShouldStoreTheSubjectSpecialisationsOfATeacherOnceEach()
    {
        var school = await SetUpSchoolAsync("Teacher Subjects", "teacher-subjects.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Ayesha", "Rafi", UserType.Teacher);

        var command = TeachingCommand(teacher, campusId) with
        {
            SubjectSpecialisations = [TeachingSubject.Physics, TeachingSubject.Mathematics, TeachingSubject.Physics],
        };
        var id = await TestApp.SendAsync<Guid>(command);

        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = id });
        profile.SubjectSpecialisations.ShouldBe([TeachingSubject.Physics, TeachingSubject.Mathematics]);
    }

    [Test]
    public async Task ShouldRefuseSubjectSpecialisationsOnANonTeachingProfile()
    {
        var school = await SetUpSchoolAsync("Subjects Non Teaching", "subjects-non-teaching.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var clerk = await AddPersonAsync("Hamza", "Iqbal", UserType.Staff);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync<Guid>(new OnboardStaffCommand
            {
                UserDetailsId = clerk,
                CampusId = campusId,
                Track = StaffTrack.NonTeaching,
                ContractType = StaffContractType.Contractual,
                DateOfBirth = Dob,
                JoiningDate = Joining,
                Department = NonTeachingDepartment.Admin,
                Designation = "Clerk",
                ShiftRoster = ShiftRoster.Morning,
                SubjectSpecialisations = [TeachingSubject.Art],
            }));
    }

    [Test]
    public async Task ShouldRefuseEligibleGradeLevelsOnANonTeachingProfile()
    {
        var school = await SetUpSchoolAsync("Grades Non Teaching", "grades-non-teaching.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var clerk = await AddPersonAsync("Omar", "Qureshi", UserType.Staff);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() =>
            TestApp.SendAsync<Guid>(new OnboardStaffCommand
            {
                UserDetailsId = clerk,
                CampusId = campusId,
                Track = StaffTrack.NonTeaching,
                ContractType = StaffContractType.Contractual,
                DateOfBirth = Dob,
                JoiningDate = Joining,
                Department = NonTeachingDepartment.Admin,
                Designation = "Clerk",
                ShiftRoster = ShiftRoster.Morning,
                EligibleGradeLevels = [ClassLevel.Prep],
            }));
    }
}
