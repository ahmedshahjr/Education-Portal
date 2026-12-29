using EducationPortal.Application.StaffProfiles.Queries.GetIbanChanges;
using EducationPortal.Application.StaffProfiles.Commands.UnmaskStaffSecureField;
using EducationPortal.Application.StaffProfiles.Commands.DecideIbanChange;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StaffProfiles.Commands.SetStaffSecureDetails;
using EducationPortal.Application.StaffProfiles.Dtos;
using EducationPortal.Application.StaffProfiles.Queries.GetStaffProfile;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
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
/// The regional staff id and the bank account of a staff member (EDP-52). Both are stored encrypted and only their last four
/// characters are returned. An IBAN must be valid and may belong to one staff member of a school only. The other school's
/// staff and a campus the user is not assigned to are refused, and the HR &amp; Payroll module must be on.
/// </summary>
public class SetStaffSecureDetailsTests : TestBase
{
    private static readonly DateOnly Dob = new(1990, 5, 1);
    private static readonly DateOnly Joining = new(2026, 8, 1);

    // Standard published example IBANs (valid mod-97 check).
    private const string GbIban = "GB82 WEST 1234 5698 7654 32";
    private const string DeIban = "DE89 3704 0044 0532 0130 00";

    [Test]
    public async Task ShouldStoreTheRegionalIdAndIbanEncryptedAndReturnOnlyTheLastFourCharacters()
    {
        var school = await SetUpSchoolAsync("Secure Details", "secure-details.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Hina", "Khan", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = "RSI-2026-0042", Iban = GbIban });

        var waiting = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = profileId });
        waiting.RegionalStaffIdLast4.ShouldBe("0042");
        waiting.IbanLast4.ShouldBeNull();

        await ApproveLatestIbanAsync(school.Id, profileId);
        var profile = await TestApp.SendAsync<StaffProfileDto>(new GetStaffProfileQuery { Id = profileId });
        profile.IbanLast4.ShouldBe("5432");

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var stored = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().StaffProfiles.SingleAsync(s => s.PublicId == profileId);
        stored.RegionalStaffIdEncrypted.ShouldNotBeNull();
        stored.RegionalStaffIdEncrypted.ShouldNotContain("RSI-2026-0042");
        stored.IbanEncrypted.ShouldNotBeNull();
        stored.IbanEncrypted.ShouldNotContain("GB82WEST12345698765432");
        stored.IbanBlindIndex.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnIbanWithAWrongCheckDigitsOrAnUnknownCountryShape()
    {
        var school = await SetUpSchoolAsync("Bad Iban", "bad-iban.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Sara", "Ahmed", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var wrongCheck = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, Iban = "GB82 WEST 1234 5698 7654 33" }));
        wrongCheck.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.Iban));

        var badShape = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, Iban = "1234 WEST 1234 5698 7654 32" }));
        badShape.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.Iban));
    }

    [Test]
    public async Task ShouldRefuseARegionalIdWithCharactersOutsideTheAllowedSetOrOverThirtyCharacters()
    {
        var school = await SetUpSchoolAsync("Bad Regional Id", "bad-regional.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Bilal", "Hassan", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        var withSpace = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = "RSI 42" }));
        withSpace.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.RegionalStaffId));

        var tooLong = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = new string('9', 31) }));
        tooLong.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.RegionalStaffId));

        // The boundary: exactly 30 characters is accepted.
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = new string('9', 30) });
    }

    [Test]
    public async Task ShouldRefuseAnIbanThatAnotherStaffMemberOfTheSchoolAlreadyHas()
    {
        var school = await SetUpSchoolAsync("Shared Iban", "shared-iban.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var first = await AddPersonAsync("Ali", "Raza", UserType.Teacher);
        var second = await AddPersonAsync("Yusuf", "Tariq", UserType.Teacher);
        var firstId = await TestApp.SendAsync<Guid>(TeachingCommand(first, campusId));
        var secondId = await TestApp.SendAsync<Guid>(TeachingCommand(second, campusId));

        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = firstId, Iban = GbIban });

        // The same account with spaces removed or in another layout is still the same account.
        var duplicate = await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = secondId, Iban = "gb82west12345698765432" }));
        duplicate.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.Iban));

        // Another account is accepted for the second member.
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = secondId, Iban = DeIban });
    }

    [Test]
    public async Task ShouldNotFindAStaffMemberOfAnotherSchool()
    {
        var school = await SetUpSchoolAsync("Owner School", "owner-school.localhost");
        var other = await SetUpSchoolAsync("Outsider School", "outsider-school.localhost");
        TestApp.UseTenant(other.Id);
        var (otherCampus, _) = await MainCampusAsync(other.Id);
        var outsider = await AddPersonAsync("Hassan", "Ali", UserType.Teacher);
        var otherProfile = await TestApp.SendAsync<Guid>(TeachingCommand(outsider, otherCampus));
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = otherProfile, RegionalStaffId = "RSI-1" }));
    }

    [Test]
    public async Task ShouldRefuseAStaffMemberOfACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Campus Secure", "campus-secure.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Maryam", "Noor", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));

        // The clerk has the right on every campus but is assigned to none; the clerk signs in last.
        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@campus-secure.local", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = "RSI-9" }));
    }

    [Test]
    public async Task ShouldRefuseTheChangeWhenTheHrPayrollModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Module Secure", "module-secure.localhost");

        // Switched off before any request, so no entitlement of this school is cached yet (the module check runs first).
        await SwitchModuleAsync(ModuleCode.HrPayroll, active: false);
        try
        {
            TestApp.UseTenant(school.Id);
            await Should.ThrowAsync<ModuleNotEnabledException>(() =>
                TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = Guid.NewGuid(), RegionalStaffId = "RSI-3" }));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.HrPayroll, active: true);
        }
    }

    [Test]
    public async Task ShouldNotLetTheRequesterDecideTheirOwnBankAccountChange()
    {
        var school = await SetUpSchoolAsync("Own Iban", "own-iban.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var teacher = await AddPersonAsync("Nida", "Shah", UserType.Teacher);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(teacher, campusId));
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, Iban = GbIban });
        var change = (await TestApp.SendAsync<IReadOnlyList<IbanChangeDto>>(new GetIbanChangesQuery { StaffId = profileId })).Single();

        var own = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new DecideIbanChangeCommand { ChangeId = change.Id, Approve = true }));
        own.Errors.ShouldContainKey(nameof(DecideIbanChangeCommand.ChangeId));

        // A second request cannot be queued while one is pending.
        var second = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, Iban = DeIban }));
        second.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.Iban));
    }

    [Test]
    public async Task ShouldRefuseARegionalIdThatAnotherStaffMemberHasInAnyCase()
    {
        var school = await SetUpSchoolAsync("Shared Id", "shared-id.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var firstId = await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Ali", "Raza", UserType.Teacher), campusId));
        var secondId = await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Omar", "Zaid", UserType.Teacher), campusId));
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = firstId, RegionalStaffId = "AB-100" });

        var duplicate = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = secondId, RegionalStaffId = "ab-100" }));
        duplicate.Errors.ShouldContainKey(nameof(SetStaffSecureDetailsCommand.RegionalStaffId));
    }

    [Test]
    public async Task ShouldRevealAMaskedValueOnlyWithTheUnmaskRight()
    {
        var school = await SetUpSchoolAsync("Unmask Staff", "unmask-staff.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Sana", "Iqbal", UserType.Teacher), campusId));
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, RegionalStaffId = "RSI-55", Iban = GbIban });
        await ApproveLatestIbanAsync(school.Id, profileId);

        var iban = await TestApp.SendAsync<string>(new UnmaskStaffSecureFieldCommand { Id = profileId, Field = StaffSecureField.Iban });
        iban.ShouldBe("GB82WEST12345698765432");
        var staffId = await TestApp.SendAsync<string>(new UnmaskStaffSecureFieldCommand { Id = profileId, Field = StaffSecureField.RegionalStaffId });
        staffId.ShouldBe("RSI-55");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@unmask-staff.localhost", TestApp.AdministratorPassword, []);
        await GiveRightsAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<string>(new UnmaskStaffSecureFieldCommand { Id = profileId, Field = StaffSecureField.Iban }));
    }

    [Test]
    public async Task ShouldNotDecideAnotherSchoolsBankAccountChange()
    {
        var school = await SetUpSchoolAsync("Iban Owner", "iban-owner.localhost");
        var other = await SetUpSchoolAsync("Iban Other", "iban-other.localhost");
        TestApp.UseTenant(school.Id);
        var (campusId, _) = await MainCampusAsync(school.Id);
        var profileId = await TestApp.SendAsync<Guid>(TeachingCommand(await AddPersonAsync("Rida", "Khan", UserType.Teacher), campusId));
        await TestApp.SendAsync(new SetStaffSecureDetailsCommand { Id = profileId, Iban = GbIban });
        var change = (await TestApp.SendAsync<IReadOnlyList<IbanChangeDto>>(new GetIbanChangesQuery { StaffId = profileId })).Single();

        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new DecideIbanChangeCommand { ChangeId = change.Id, Approve = true }));
    }

    /// <summary>A second administrator approves the newest pending change, as the owner would.</summary>
    private static async Task ApproveLatestIbanAsync(int schoolId, Guid profileId)
    {
        var change = (await TestApp.SendAsync<IReadOnlyList<IbanChangeDto>>(new GetIbanChangesQuery { StaffId = profileId })).First();
        await TestApp.RunAsUserAsync(schoolId, $"approver-{schoolId}-{change.Id:N}@school.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(schoolId);
        await TestApp.SendAsync(new DecideIbanChangeCommand { ChangeId = change.Id, Approve = true });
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
}
