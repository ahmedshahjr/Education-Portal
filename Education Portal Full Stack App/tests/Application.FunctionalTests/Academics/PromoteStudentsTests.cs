using EducationPortal.Application.Academics.Commands.CreateCourse;
using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.RecordScore;
using EducationPortal.Application.Exams.Commands.CreateExamPaper;
using EducationPortal.Application.Exams.Commands.CreateExamTerm;
using EducationPortal.Application.Exams.Commands.ReviewMarkSheet;
using EducationPortal.Application.Exams.Commands.SubmitMarkSheet;
using EducationPortal.Application.Exams.Common;
using EducationPortal.Application.Exams.Queries.GetMarkSheet;
using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Academics.Commands.PromoteStudents;
using EducationPortal.Application.Academics.Queries.GetClassSections;
using EducationPortal.Application.Academics.Queries.GetClassEnrolments;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Academics;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// Year-end promotion of a class (EDP-38). Covers the promote and chain, graduate, a safe re-run, the seat check, the target
/// rules, and the denial cases: another school, the Exams right on the campus, and the Exams module switched off.
/// </summary>
public class PromoteStudentsTests : TestBase
{
    [Test]
    public async Task ShouldPromoteTheListedStudentsIntoTheNextYearAndChainTheirEnrolment()
    {
        var school = await SetUpSchoolAsync("Promote One", "promote-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(ali, thisYear);
        await EnrolAsync(sara, thisYear);

        var result = await TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        });

        result.ShouldSatisfyAllConditions(
            r => r.Promoted.ShouldBe(1),
            r => r.Repeated.ShouldBe(0),
            r => r.Graduated.ShouldBe(0),
            r => r.Skipped.ShouldBe(0));

        var rows = await ReadEnrolmentsAsync(school.Id);
        rows.Count(r => r.Status == EnrolmentStatus.Completed).ShouldBe(1);
        rows.Single(r => r.Status == EnrolmentStatus.Active && r.PreviousEnrolmentId is not null).StudentUserDetailsId.ShouldBeGreaterThan(0);
        rows.Count(r => r.Status == EnrolmentStatus.Active && r.PreviousEnrolmentId is null).ShouldBe(1); // Sara is left where she was.
    }

    [Test]
    public async Task ShouldGraduateAStudentAndLeaveRerunningSafe()
    {
        var school = await SetUpSchoolAsync("Promote Graduate", "promote-graduate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var omar = await AdmitAsync("Omar", "Farooq");
        var final = await ClassOfferingAsync(campus, ClassLevel.ALevel, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.ALevel, "2027-28", seats: 30);
        await EnrolAsync(omar, final);

        var command = new PromoteStudentsCommand
        {
            SourceClassOfferingId = final,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = omar, Decision = PromotionDecision.Graduate }],
        };

        (await TestApp.SendAsync<PromotionResultDto>(command)).Graduated.ShouldBe(1);
        var second = await TestApp.SendAsync<PromotionResultDto>(command);

        second.ShouldSatisfyAllConditions(r => r.Graduated.ShouldBe(0), r => r.Skipped.ShouldBe(1));
        (await ReadEnrolmentsAsync(school.Id)).Single().Status.ShouldBe(EnrolmentStatus.Graduated);
        var profile = await TestApp.SendAsync<EducationPortal.Application.StudentDirectory.Dtos.StudentProfileDto>(
            new EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile.GetStudentProfileQuery(omar));
        profile.Status.ShouldBe(StudentStatus.Graduated);
        profile.StatusHistory.ShouldHaveSingleItem().To.ShouldBe(StudentStatus.Graduated);
    }

    [Test]
    public async Task ShouldRefuseWhenTheNextYearClassHasNoFreeSeat()
    {
        var school = await SetUpSchoolAsync("Promote Seats", "promote-seats.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var full = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 0);
        await EnrolAsync(ali, thisYear);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = full,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        }));
        (await ReadEnrolmentsAsync(school.Id)).Single().Status.ShouldBe(EnrolmentStatus.Active);
    }

    [Test]
    public async Task ShouldRefuseATargetInTheSameYearOrAStudentToRepeatWithNoRepeatClass()
    {
        var school = await SetUpSchoolAsync("Promote Target", "promote-target.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var alsoThisYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2026-27", seats: 30);
        await EnrolAsync(ali, thisYear);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = alsoThisYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = alsoThisYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Repeat }],
        }));
    }

    [Test]
    public async Task ShouldNotPromoteAnotherSchoolsClass()
    {
        var two = await SetUpSchoolAsync("Promote Two", "promote-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var studentOfTwo = await AdmitAsync("Omar", "Farooq");
        var classOfTwo = await ClassOfferingAsync(campusOfTwo, ClassLevel.Class1, "2026-27", seats: 30);
        var nextOfTwo = await ClassOfferingAsync(campusOfTwo, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(studentOfTwo, classOfTwo);

        var one = await SetUpSchoolAsync("Promote Isolation", "promote-iso.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = classOfTwo,
            PromoteToClassOfferingId = nextOfTwo,
            Decisions = [new PromotionDecisionItem { StudentId = studentOfTwo, Decision = PromotionDecision.Promote }],
        }));
    }

    [Test]
    public async Task ShouldRefuseAUserWithoutTheApproveRightOnTheCampus()
    {
        var school = await SetUpSchoolAsync("Promote No Right", "promote-no-right.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(ali, thisYear);

        // A signed-in person with no role holds no Exams Approve right, so the promotion is refused.
        await TestApp.RunAsUserAsync(school.Id, "clerk@promote-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        }));
    }

    [Test]
    public async Task ShouldRefuseThePromotionWhenTheExamsModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Promote Module Off", "promote-module-off.localhost");

        // The master switches Exams off before the school's entitlements are first read, so the cached set has it off.
        // The switch is restored afterwards.
        await SwitchModuleAsync(ModuleCode.Exams, active: false);
        try
        {
            var campus = await MainCampusPublicIdAsync(school.Id);
            TestApp.UseTenant(school.Id);
            var ali = await AdmitAsync("Ali", "Khan");
            var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
            var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
            await EnrolAsync(ali, thisYear);

            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
            {
                SourceClassOfferingId = thisYear,
                PromoteToClassOfferingId = nextYear,
                Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
            }));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Exams, active: true);
        }
    }

    [Test]
    public async Task ShouldShowEachStudentsResultOverTheApprovedPapersOfTheClass()
    {
        var school = await SetUpSchoolAsync("Promote Results", "promote-results.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        var omar = await AdmitAsync("Omar", "Malik");
        var zain = await AdmitAsync("Zain", "Raza");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        await EnrolAsync(ali, thisYear);
        await EnrolAsync(sara, thisYear);
        await EnrolAsync(omar, thisYear);
        await EnrolAsync(zain, thisYear);

        var teacher = UserDetails.Create(school.Id, "Tara", null, "Teacher", UserType.Teacher, null);
        await TestApp.AddAsync(teacher);
        var scale = GradingScale.Create(school.Id, "Standard", [new GradeBand(0m, 39.99m, "F", 0m), new GradeBand(40m, 100m, "A", 4m)]);
        await TestApp.AddAsync(scale);
        var course = await TestApp.SendAsync<Guid>(new CreateCourseCommand { ClassOfferingId = thisYear, Name = "Math", TeacherId = teacher.PublicId });
        var submitter = await TestApp.RunAsUserAsync(school.Id, $"teacher@promote-results.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var principal = await TestApp.RunAsUserAsync(school.Id, $"principal@promote-results.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);

        var term = await TestApp.SendAsync<Guid>(new CreateExamTermCommand { CampusId = campus, Name = "Mid Term", AcademicYear = "2026-27", GradingScaleId = scale.PublicId });
        var paper = await TestApp.SendAsync<Guid>(new CreateExamPaperCommand
        {
            ExamTermId = term,
            CourseId = course,
            PaperDate = DateOnly.FromDateTime(DateTime.UtcNow),
            MaximumMarks = 100m,
            PassingMarks = 40m,
            Weight = 20m,
        });
        var assessment = (await TestApp.SendAsync<MarkSheetDetailDto>(new GetMarkSheetQuery { ExamPaperId = paper })).AssessmentId;
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessment, StudentId = ali, Value = 80m });
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessment, StudentId = sara, Value = 30m });
        await TestApp.SendAsync(new RecordScoreCommand { AssessmentId = assessment, StudentId = zain, Exempt = true });
        TestApp.RunAsExistingUser(school.Id, submitter, [Roles.Administrator]);
        await TestApp.SendAsync(new SubmitMarkSheetCommand { ExamPaperId = paper });
        TestApp.RunAsExistingUser(school.Id, principal, [Roles.Administrator]);
        await TestApp.SendAsync(new ApproveMarkSheetCommand { ExamPaperId = paper });

        var list = await TestApp.SendAsync<IReadOnlyList<ClassEnrolmentDto>>(new GetClassEnrolmentsQuery { ClassOfferingId = thisYear });

        // Ali is above the passing marks, Sara is below them, and Omar has no score in the approved paper yet.
        // Zain is exempt from the only paper, which is not a failure.
        list.Select(e => (e.StudentId, e.FinalResult)).ShouldBe([(ali, FinalExamResult.Pass), (omar, FinalExamResult.Pending), (sara, FinalExamResult.Fail), (zain, FinalExamResult.Pending)]);
    }

    [Test]
    public async Task ShouldCloseTheSourceYearOnlyWhenAskedToAndLeaveItOpenOtherwise()
    {
        var school = await SetUpSchoolAsync("Promote Close", "promote-close.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(ali, thisYear);
        await EnrolAsync(sara, thisYear);
        var year = AcademicYear.Create(school.Id, "2026-27", new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31));
        await TestApp.AddAsync(year);

        await TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        });
        (await ReadAcademicYearStatusAsync(school.Id, "2026-27")).ShouldNotBe(AcademicYearStatus.Closed);

        await TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = sara, Decision = PromotionDecision.Promote }],
            CloseSourceYear = true,
        });
        (await ReadAcademicYearStatusAsync(school.Id, "2026-27")).ShouldBe(AcademicYearStatus.Closed);
    }

    [Test]
    public async Task ShouldPutPromotedStudentsInTheChosenSectionAndRefuseASectionOfAnotherClass()
    {
        var school = await SetUpSchoolAsync("Promote Sections", "promote-sections.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(ali, thisYear);
        var oldSection = await SectionAsync(thisYear, "A");
        var newSection = await SectionAsync(nextYear, "B");
        var command = new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            PromoteToSectionId = oldSection,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        };

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<PromotionResultDto>(command));
        await TestApp.SendAsync<PromotionResultDto>(command with { PromoteToSectionId = newSection });

        var sections = await TestApp.SendAsync<IReadOnlyList<ClassSectionDto>>(new GetClassSectionsQuery { ClassOfferingId = nextYear });
        sections.ShouldHaveSingleItem().StudentIds.ShouldBe([ali]);
    }

    [Test]
    public async Task ShouldNotListTheSectionsOfAnotherSchoolsClass()
    {
        var two = await SetUpSchoolAsync("Sections Two", "sections-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var classOfTwo = await ClassOfferingAsync(campusOfTwo, ClassLevel.Class1, "2026-27", seats: 30);
        await SectionAsync(classOfTwo, "A");

        var one = await SetUpSchoolAsync("Sections One", "sections-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<IReadOnlyList<ClassSectionDto>>(new GetClassSectionsQuery { ClassOfferingId = classOfTwo }));
    }

    private static Task<Guid> SectionAsync(Guid classOffering, string name) =>
        TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = classOffering, Name = name });

    private static async Task<AcademicYearStatus> ReadAcademicYearStatusAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.AcademicYears.Where(y => y.SchoolId == schoolId && y.Name == name).Select(y => y.Status).SingleAsync();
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

    [Test]
    public async Task ShouldListTheStudentsOfAClassWithTheirEnrolmentStatus()
    {
        var school = await SetUpSchoolAsync("Promote List", "promote-list.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await AdmitAsync("Ali", "Khan");
        var sara = await AdmitAsync("Sara", "Ahmed");
        var thisYear = await ClassOfferingAsync(campus, ClassLevel.Class1, "2026-27", seats: 30);
        var nextYear = await ClassOfferingAsync(campus, ClassLevel.Class2, "2027-28", seats: 30);
        await EnrolAsync(ali, thisYear);
        await EnrolAsync(sara, thisYear);
        await TestApp.SendAsync<PromotionResultDto>(new PromoteStudentsCommand
        {
            SourceClassOfferingId = thisYear,
            PromoteToClassOfferingId = nextYear,
            Decisions = [new PromotionDecisionItem { StudentId = ali, Decision = PromotionDecision.Promote }],
        });

        var list = await TestApp.SendAsync<IReadOnlyList<ClassEnrolmentDto>>(new GetClassEnrolmentsQuery { ClassOfferingId = thisYear });

        list.Select(e => (e.StudentId, e.Status)).ShouldBe([(ali, EnrolmentStatus.Completed), (sara, EnrolmentStatus.Active)]);
    }

    [Test]
    public async Task ShouldNotListAnotherSchoolsClassAndRefuseAUserWithoutTheExamsRight()
    {
        var two = await SetUpSchoolAsync("Promote List Two", "promote-list-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var classOfTwo = await ClassOfferingAsync(campusOfTwo, ClassLevel.Class1, "2026-27", seats: 30);

        var one = await SetUpSchoolAsync("Promote List One", "promote-list-one.localhost");
        TestApp.UseTenant(one.Id);
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        var classOfOne = await ClassOfferingAsync(campusOfOne, ClassLevel.Class1, "2026-27", seats: 30);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<ClassEnrolmentDto>>(new GetClassEnrolmentsQuery { ClassOfferingId = classOfTwo }));

        await TestApp.RunAsUserAsync(one.Id, "clerk@promote-list-one.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<ClassEnrolmentDto>>(new GetClassEnrolmentsQuery { ClassOfferingId = classOfOne }));
    }

    private static async Task<List<EnrolmentRow>> ReadEnrolmentsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Enrolments.Where(e => e.SchoolId == schoolId)
            .Select(e => new EnrolmentRow(e.StudentUserDetailsId, e.Status, e.PreviousEnrolmentId))
            .ToListAsync();
    }

    private sealed record EnrolmentRow(int StudentUserDetailsId, EnrolmentStatus Status, int? PreviousEnrolmentId);

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Exams]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> AdmitAsync(string firstName, string lastName) =>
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

    private static async Task EnrolAsync(Guid student, Guid classOffering) =>
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOffering });

    private static async Task<Guid> ClassOfferingAsync(Guid campus, ClassLevel level, string academicYear, int seats) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = level,
            AcademicYear = academicYear,
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = seats,
            SeatsAvailable = seats,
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
}
