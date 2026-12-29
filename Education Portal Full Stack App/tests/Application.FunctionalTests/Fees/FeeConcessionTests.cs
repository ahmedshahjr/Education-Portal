using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.CreateFeeHead;
using EducationPortal.Application.Fees.Commands.DecideFeeConcession;
using EducationPortal.Application.Fees.Commands.ProposeFeeConcession;
using EducationPortal.Application.Fees.Commands.RevokeFeeConcession;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeConcessions;
using EducationPortal.Application.Fees.Queries.GetSiblingRank;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>
/// Fee concessions (EDP-40): a proposal stays pending until another account approves it with a reason; the proposer cannot
/// approve it (403); an approved concession can be revoked from a date; another school's concession is not found; the Fees
/// module must be on. Also the sibling rank of a student in its household.
/// </summary>
public class FeeConcessionTests : TestBase
{
    [Test]
    public async Task ShouldProposeApproveAndRevokeAConcessionAsDifferentAccounts()
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Flow", "concession-flow.localhost");
        var proposer = await ProposeAsync(campus, student);

        var pending = (await ListAsync()).Single(c => c.Id == proposer);
        pending.Status.ShouldBe(FeeConcessionStatus.Pending);

        await TestApp.RunAsUserAsync(school.Id, "principal@concession-flow.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = proposer, Decision = FeeConcessionDecision.Approve, Reason = "Merit list" });
        (await ListAsync()).Single(c => c.Id == proposer).Status.ShouldBe(FeeConcessionStatus.Approved);

        await TestApp.SendAsync(new RevokeFeeConcessionCommand { ConcessionId = proposer, EffectiveDate = new DateOnly(2026, 12, 31), Reason = "Scholarship ended" });
        var revoked = (await ListAsync()).Single(c => c.Id == proposer);
        revoked.Status.ShouldBe(FeeConcessionStatus.Revoked);
        revoked.ValidTo.ShouldBe(new DateOnly(2026, 12, 30));
        // The history names accounts by user name, never by account id (EDP-40).
        revoked.DecisionBy.ShouldBe("principal@concession-flow.localhost");
        revoked.ProposedBy.ShouldContain("@");
    }

    [Test]
    public async Task ShouldRefuseRevokingAConcessionThatIsNotApproved()
    {
        var (_, campus, student) = await SetUpSchoolWithStudentAsync("Concession Revoke Pending", "concession-revoke-pending.localhost");
        var concession = await ProposeAsync(campus, student);

        // A pending concession is a validation error (400), not an unhandled exception (500).
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(
            new RevokeFeeConcessionCommand { ConcessionId = concession, EffectiveDate = new DateOnly(2026, 12, 31), Reason = "Too early" }));
        (await ListAsync()).Single(c => c.Id == concession).Status.ShouldBe(FeeConcessionStatus.Pending);
    }

    // ProposeAsync makes a concession that starts on 2026-04-01: a revocation on or before that day is a 400, not a 500.
    [TestCase("2026-04-01")]
    [TestCase("2026-03-01")]
    public async Task ShouldRefuseRevokingOnOrBeforeTheFirstValidDay(string effectiveDate)
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Early", "concession-early.localhost");
        var concession = await ProposeAsync(campus, student);
        await TestApp.RunAsUserAsync(school.Id, "principal@concession-early.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = concession, Decision = FeeConcessionDecision.Approve, Reason = "Merit list" });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(
            new RevokeFeeConcessionCommand { ConcessionId = concession, EffectiveDate = DateOnly.Parse(effectiveDate, System.Globalization.CultureInfo.InvariantCulture), Reason = "Too early" }));

        (await ListAsync()).Single(c => c.Id == concession).Status.ShouldBe(FeeConcessionStatus.Approved);
    }

    [Test]
    public async Task ShouldRefuseAnApprovalByTheProposer()
    {
        var (_, campus, student) = await SetUpSchoolWithStudentAsync("Concession Self", "concession-self.localhost");
        var concession = await ProposeAsync(campus, student);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(
            new DecideFeeConcessionCommand { ConcessionId = concession, Decision = FeeConcessionDecision.Approve, Reason = "My own" }));
        (await ListAsync()).Single(c => c.Id == concession).Status.ShouldBe(FeeConcessionStatus.Pending);
    }

    [Test]
    public async Task ShouldNotFindAnotherSchoolsConcession()
    {
        var (mine, _, _) = await SetUpSchoolWithStudentAsync("Concession Mine", "concession-mine.localhost");
        var (_, otherCampus, otherStudent) = await SetUpSchoolWithStudentAsync("Concession Other", "concession-other.localhost");
        var theirs = await ProposeAsync(otherCampus, otherStudent);

        TestApp.UseTenant(mine.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(
            new DecideFeeConcessionCommand { ConcessionId = theirs, Decision = FeeConcessionDecision.Reject, Reason = "Not mine" }));
    }

    [Test]
    public async Task ShouldRefuseTheListWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Concession Module Off", "concession-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@concession-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<FeeConcessionDto>>(new GetFeeConcessionsQuery()));
    }

    [Test]
    public async Task ShouldRankSiblingsInTheirHouseholdByAdmissionDate()
    {
        var (_, _, first) = await SetUpSchoolWithStudentAsync("Sibling Rank", "sibling-rank.localhost");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-RANK1" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = first, Reason = "Siblings" });
        var second = await AdmitAsync("Sara", "Khan", "+15555550300");
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = second, Reason = "Siblings" });

        var firstRank = await TestApp.SendAsync<SiblingRankDto>(new GetSiblingRankQuery { StudentId = first });
        var secondRank = await TestApp.SendAsync<SiblingRankDto>(new GetSiblingRankQuery { StudentId = second });

        firstRank.Rank.ShouldBe(1);
        firstRank.HouseholdSize.ShouldBe(2);
        secondRank.Rank.ShouldBe(2);
    }

    [Test]
    public async Task ShouldNameTheFeeHeadsAConcessionAppliesToAndListTheirCodes()
    {
        var (_, campus, student) = await SetUpSchoolWithStudentAsync("Concession Heads", "concession-heads.localhost");
        var tuition = await CreateHeadAsync("TUITION", "Tuition");
        var transport = await CreateHeadAsync("TRANSPORT", "Transport");

        var concession = await TestApp.SendAsync<Guid>(ProposalWithHeads(campus, student, [transport, tuition]));

        var listed = (await ListAsync()).Single(c => c.Id == concession);
        listed.FeeHeadIds.ShouldBe([transport, tuition]);
        listed.FeeHeadCodes.ShouldBe(["TRANSPORT", "TUITION"]);
    }

    [Test]
    public async Task ShouldListNoHeadsForAConcessionThatNamesNone()
    {
        var (_, campus, student) = await SetUpSchoolWithStudentAsync("Concession All Heads", "concession-all-heads.localhost");
        await CreateHeadAsync("TUITION", "Tuition");

        var concession = await ProposeAsync(campus, student);

        var listed = (await ListAsync()).Single(c => c.Id == concession);
        listed.FeeHeadIds.ShouldBeEmpty();
        listed.FeeHeadCodes.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAFeeHeadOfAnotherSchool()
    {
        var (mine, campus, student) = await SetUpSchoolWithStudentAsync("Concession Head Mine", "concession-head-mine.localhost");
        await SetUpSchoolWithStudentAsync("Concession Head Other", "concession-head-other.localhost");
        var theirs = await CreateHeadAsync("TUITION", "Tuition");

        TestApp.UseTenant(mine.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(ProposalWithHeads(campus, student, [theirs])));
        (await ListAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAFeeHeadNamedTwice()
    {
        var (_, campus, student) = await SetUpSchoolWithStudentAsync("Concession Twice", "concession-twice.localhost");
        var tuition = await CreateHeadAsync("TUITION", "Tuition");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(ProposalWithHeads(campus, student, [tuition, tuition])));
    }

    [Test]
    public async Task ShouldRefuseAProposalNamingFeeHeadsWhenTheFeesModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Concession Heads Module Off", "concession-heads-module-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, "admin@concession-heads-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<Guid>(ProposalWithHeads(Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()])));
    }

    [Test]
    public async Task ShouldRefuseAProposalNamingHeadsFromAUserWithoutTheFeesRight()
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Heads Denied", "concession-heads-denied.localhost");
        var tuition = await CreateHeadAsync("TUITION", "Tuition");
        await TestApp.RunAsUserAsync(school.Id, "clerk@concession-heads-denied.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(ProposalWithHeads(campus, student, [tuition])));
    }

    [Test]
    public async Task ShouldExplainARefusedEarlyRevocationInWords()
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Message", "concession-message.localhost");
        var concession = await ProposeAsync(campus, student);
        await TestApp.RunAsUserAsync(school.Id, "principal@concession-message.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = concession, Decision = FeeConcessionDecision.Approve, Reason = "Merit list" });

        var refused = await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(
            new RevokeFeeConcessionCommand { ConcessionId = concession, EffectiveDate = new DateOnly(2026, 4, 1), Reason = "Too early" }));

        refused.Errors[nameof(RevokeFeeConcessionCommand.EffectiveDate)].ShouldHaveSingleItem().ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldBlockProposeDecideAndRevokeWhenTheFeesConcessionsPeriodIsLocked()
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Locked", "concession-locked.localhost", ModuleCode.DataLocks);
        var pending = await ProposeAsync(campus, student);
        var approved = await ProposeAsync(campus, student);
        await TestApp.RunAsUserAsync(school.Id, "principal@concession-locked.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        await TestApp.SendAsync(new DecideFeeConcessionCommand { ConcessionId = approved, Decision = FeeConcessionDecision.Approve, Reason = "Merit list" });

        // Today in the earliest time zone, so the cutoff is never in the campus's future.
        var cutoff = DateOnly.FromDateTime(DateTime.UtcNow);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.FeesConcessions, CutoffDate = cutoff });

        await Should.ThrowAsync<DataLockViolationException>(() => ProposeAsync(campus, student));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(
            new DecideFeeConcessionCommand { ConcessionId = pending, Decision = FeeConcessionDecision.Reject, Reason = "Locked" }));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(
            new RevokeFeeConcessionCommand { ConcessionId = approved, EffectiveDate = new DateOnly(2027, 1, 1), Reason = "Locked" }));
    }

    [Test]
    public void ShouldRequireAReasonToRevoke()
    {
        var validator = new RevokeFeeConcessionCommandValidator();

        validator.Validate(new RevokeFeeConcessionCommand { ConcessionId = Guid.NewGuid(), EffectiveDate = new DateOnly(2027, 1, 1), Reason = " " }).IsValid.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldRefuseTheSiblingRankOfAStudentOutsideTheUsersCampuses()
    {
        var (school, _, student) = await SetUpSchoolWithStudentAsync("Sibling Campus", "sibling-campus.localhost");
        await TestApp.RunAsUserAsync(school.Id, "clerk@sibling-campus.localhost", TestApp.AdministratorPassword, []);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<SiblingRankDto>(new GetSiblingRankQuery { StudentId = student }));
    }

    [Test]
    public async Task ShouldHideAnotherSchoolsConcessionsFromTheDatabaseItself()
    {
        var (mine, _, _) = await SetUpSchoolWithStudentAsync("Concession Rls Mine", "concession-rls-mine.localhost");
        var (other, otherCampus, otherStudent) = await SetUpSchoolWithStudentAsync("Concession Rls Other", "concession-rls-other.localhost");
        await ProposeAsync(otherCampus, otherStudent);

        (await CountConcessionsAsTenantAsync(other)).ShouldBe(1);
        (await CountConcessionsAsTenantAsync(mine)).ShouldBe(0);
    }

    /// <summary>Counts the rows in SQL, which no query filter touches, as the application's restricted database role: only row-level security hides them.</summary>
    private static async Task<int> CountConcessionsAsTenantAsync(EntityIds school)
    {
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Database.SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM fees.\"FeeConcessions\"").SingleAsync();
    }

    [Test]
    public void ShouldRefuseAMissingOrLongAcademicYearInTheValidator()
    {
        var proposal = new ProposeFeeConcessionCommandValidator();
        var campus = Guid.NewGuid();
        var student = Guid.NewGuid();

        proposal.Validate(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit") with { AcademicYear = "" }).IsValid.ShouldBeFalse();
        proposal.Validate(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit") with { AcademicYear = "2026-2027X" }).IsValid.ShouldBeFalse();
        proposal.Validate(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit") with { AcademicYear = "2026-2027" }).IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldStoreTheAcademicYearOfAConcessionAndFilterTheListByIt()
    {
        var (school, campus, student) = await SetUpSchoolWithStudentAsync("Concession Academic Year", "concession-academic-year.localhost");
        await TestApp.RunAsUserAsync(school.Id, "principal@concession-academic-year.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        await TestApp.SendAsync<Guid>(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit list 2026"));
        await TestApp.SendAsync<Guid>(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit list 2025") with { AcademicYear = "2025-26" });

        var all = await ListAsync();
        all.Select(c => c.AcademicYear).OrderBy(y => y).ToList().ShouldBe(["2025-26", "2026-27"]);

        var lastYear = await TestApp.SendAsync<IReadOnlyList<FeeConcessionDto>>(new GetFeeConcessionsQuery { AcademicYear = "2025-26" });
        lastYear.Count.ShouldBe(1);
        lastYear[0].Reason.ShouldBe("Merit list 2025");
    }

    [Test]
    public void ShouldRefuseAPercentageOverHundredAndAnEmptyReasonInTheValidators()
    {
        var proposal = new ProposeFeeConcessionCommandValidator();
        var campus = Guid.NewGuid();
        var student = Guid.NewGuid();

        proposal.Validate(Proposal(campus, student, FeeDiscountType.Percent, 101m, "Merit")).IsValid.ShouldBeFalse();
        proposal.Validate(Proposal(campus, student, FeeDiscountType.Percent, 100m, "Merit")).IsValid.ShouldBeTrue();
        proposal.Validate(Proposal(campus, student, FeeDiscountType.Amount, 500m, "")).IsValid.ShouldBeFalse();
        proposal.Validate(Proposal(campus, student, FeeDiscountType.Amount, 0m, "Need")).IsValid.ShouldBeFalse();

        var decide = new DecideFeeConcessionCommandValidator();
        decide.Validate(new DecideFeeConcessionCommand { ConcessionId = Guid.NewGuid(), Decision = FeeConcessionDecision.Approve, Reason = " " }).IsValid.ShouldBeFalse();
    }

    private static ProposeFeeConcessionCommand Proposal(Guid campus, Guid student, FeeDiscountType type, decimal value, string reason) => new()
    {
        CampusId = campus,
        StudentId = student,
        Kind = FeeConcessionKind.Merit,
        DiscountType = type,
        Value = value,
        ValidFrom = new DateOnly(2026, 4, 1),
        ValidTo = new DateOnly(2027, 3, 31),
        AcademicYear = "2026-27",
        Reason = reason,
    };

    private static ProposeFeeConcessionCommand ProposalWithHeads(Guid campus, Guid student, IReadOnlyList<Guid> feeHeads) =>
        Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit list 2026") with { FeeHeadIds = feeHeads };

    private static async Task<Guid> CreateHeadAsync(string code, string name) =>
        await TestApp.SendAsync<Guid>(new CreateFeeHeadCommand { Code = code, Name = name, TaxClassification = FeeTaxClassification.ZeroRated });

    private static async Task<Guid> ProposeAsync(Guid campus, Guid student) =>
        await TestApp.SendAsync<Guid>(Proposal(campus, student, FeeDiscountType.Percent, 10m, "Merit list 2026"));

    private static async Task<IReadOnlyList<FeeConcessionDto>> ListAsync() =>
        await TestApp.SendAsync<IReadOnlyList<FeeConcessionDto>>(new GetFeeConcessionsQuery());

    private static async Task<Guid> AdmitAsync(string firstName, string lastName, string guardianPhone) =>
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
            GuardianPhone = guardianPhone,
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });

    /// <summary>A school with the Students and Fees modules, an administrator and one admitted student.</summary>
    private static async Task<(EntityIds School, Guid Campus, Guid Student)> SetUpSchoolWithStudentAsync(string name, string domain, params ModuleCode[] extraModules)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.Fees, .. extraModules]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        var student = await AdmitAsync("Ali", "Khan", "+15555550301");
        return (school, await CampusOfAsync(school.Id), student);
    }

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        var campusId = await TestApp.MainCampusIdAsync(schoolId);

        // The test helper runs as the master tenant, so the school's own campus filter does not hide the row.
        using var scope = FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.Id == campusId).Select(c => c.PublicId).SingleAsync();
    }
}
