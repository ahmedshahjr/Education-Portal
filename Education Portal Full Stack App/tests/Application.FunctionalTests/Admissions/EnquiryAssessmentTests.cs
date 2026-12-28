using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryAssessmentResult;
using EducationPortal.Application.Admissions.Commands.ScheduleEnquiryAssessment;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetEnquiryAssessments;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// Entrance tests and interviews of an admission enquiry (EDP-28, detail tab "Assessment &amp; Interview"). Covers scheduling and
/// recording a result, the score bounds (0 to the maximum marks, both ends accepted), a finished enquiry, and the denial cases:
/// another school, a campus the user is not assigned to, and the Admissions module off.
/// </summary>
public class EnquiryAssessmentTests : TestBase
{
    private static readonly DateTimeOffset Later = DateTimeOffset.UtcNow.AddDays(5);

    [Test]
    public async Task ShouldScheduleAnInterviewAndRecordItsScoreAndRemarks()
    {
        var school = await SetUpSchoolAsync("Assessment One", "assessment-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Interview, maxMarks: 50));
        await TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 42.5m, InterviewerRemarks = "  Confident and curious.  " });

        var listed = await ListedAsync(enquiry);
        listed.Count.ShouldBe(1);
        listed[0].Id.ShouldBe(assessment);
        listed[0].Kind.ShouldBe(AssessmentKind.Interview);
        listed[0].Status.ShouldBe(AssessmentStatus.Completed);
        listed[0].MaxMarks.ShouldBe(50m);
        listed[0].Score.ShouldBe(42.5m);
        listed[0].InterviewerRemarks.ShouldBe("Confident and curious.");
    }

    [Test]
    public async Task ShouldListANewAssessmentAsScheduledWithoutAScore()
    {
        var school = await SetUpSchoolAsync("Assessment Scheduled", "assessment-scheduled.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 100));

        var listed = await ListedAsync(enquiry);
        listed.Single().Status.ShouldBe(AssessmentStatus.Scheduled);
        listed.Single().Score.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAScoreAboveTheMaximumMarks()
    {
        var school = await SetUpSchoolAsync("Assessment Above", "assessment-above.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));

        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 50.01m }));

        (await ListedAsync(enquiry)).Single().Status.ShouldBe(AssessmentStatus.Scheduled);
    }

    [Test]
    public async Task ShouldAcceptAScoreEqualToTheMaximumMarks()
    {
        var school = await SetUpSchoolAsync("Assessment Boundary", "assessment-boundary.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));

        await TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 50m });

        (await ListedAsync(enquiry)).Single().Score.ShouldBe(50m);
    }

    [Test]
    public async Task ShouldAcceptAZeroScore()
    {
        var school = await SetUpSchoolAsync("Assessment Zero", "assessment-zero.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));

        await TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 0m });

        (await ListedAsync(enquiry)).Single().Score.ShouldBe(0m);
    }

    [Test]
    public async Task ShouldRefuseANegativeScore()
    {
        var school = await SetUpSchoolAsync("Assessment Negative", "assessment-negative.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = -1m }));
    }

    [Test]
    public async Task ShouldRefuseAResultRecordedTwice()
    {
        var school = await SetUpSchoolAsync("Assessment Twice", "assessment-twice.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));
        await TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 30m });

        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 40m }));

        (await ListedAsync(enquiry)).Single().Score.ShouldBe(30m);
    }

    [Test]
    public async Task ShouldRefuseAssessingAnEnquiryThatIsClosed()
    {
        var school = await SetUpSchoolAsync("Assessment Closed", "assessment-closed.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = "Parent withdrew the application" });

        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Interview, maxMarks: 50)));
    }

    [Test]
    public async Task ShouldRefuseAssessingAnEnquiryThatIsAlreadyEnrolled()
    {
        var school = await SetUpSchoolAsync("Assessment Enrolled", "assessment-enrolled.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = offering.PublicId,
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
        });

        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Interview, maxMarks: 50)));
    }

    [Test]
    public async Task ShouldRefuseAMaximumOfZeroMarks()
    {
        var school = await SetUpSchoolAsync("Assessment No Marks", "assessment-no-marks.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 0)));
    }

    [Test]
    public async Task ShouldNotShowOrRecordAnotherSchoolsAssessment()
    {
        var two = await SetUpSchoolAsync("Assessment Two", "assessment-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfTwo));
        var assessmentOfTwo = await TestApp.SendAsync<Guid>(Schedule(enquiryOfTwo, AssessmentKind.Test, maxMarks: 50));

        var one = await SetUpSchoolAsync("Assessment One Isolation", "assessment-iso-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryAssessmentDto>>(new GetEnquiryAssessmentsQuery { EnquiryId = enquiryOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessmentOfTwo, Score = 10m }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<Guid>(Schedule(enquiryOfTwo, AssessmentKind.Interview, maxMarks: 50)));
    }

    [Test]
    public async Task ShouldRefuseAssessmentOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Assessment Unassigned", "assessment-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var assessment = await TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Test, maxMarks: 50));

        await TestApp.RunAsUserAsync(school.Id, "clerk@assessment-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(Schedule(enquiry, AssessmentKind.Interview, maxMarks: 50)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 10m }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryAssessmentDto>>(new GetEnquiryAssessmentsQuery { EnquiryId = enquiry }));
    }

    [Test]
    public async Task ShouldRefuseAssessmentWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Assessment Module Off", "assessment-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@assessment-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<Guid>(Schedule(Guid.NewGuid(), AssessmentKind.Test, maxMarks: 50)));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = Guid.NewGuid(), Score = 10m }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryAssessmentDto>>(new GetEnquiryAssessmentsQuery { EnquiryId = Guid.NewGuid() }));
    }

    private static ScheduleEnquiryAssessmentCommand Schedule(Guid enquiry, AssessmentKind kind, decimal maxMarks) => new()
    {
        EnquiryId = enquiry,
        Kind = kind,
        ScheduledAt = Later,
        MaxMarks = maxMarks,
    };

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = "Test Child",
        ParentName = "Test Parent",
        Phone = "+15555550100",
    };

    private static async Task<IReadOnlyList<EnquiryAssessmentDto>> ListedAsync(Guid enquiry) =>
        await TestApp.SendAsync<IReadOnlyList<EnquiryAssessmentDto>>(new GetEnquiryAssessmentsQuery { EnquiryId = enquiry });

    /// <summary>Creates an open class offering with one seat on the campus and returns its public id.</summary>
    private static async Task<(Guid PublicId, int Id)> ClassOfferingAsync(Guid campus)
    {
        var publicId = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 2,
            SeatsAvailable = 1,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

        var reference = (PublicId: publicId, Id: 0);
        await WithContextAsync(async context =>
        {
            var offering = await context.ClassOfferings.SingleAsync(o => o.PublicId == publicId);
            reference = (publicId, offering.Id);
        });
        return reference;
    }

    /// <summary>A school with the Admissions module and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }

    private static async Task WithContextAsync(Func<ApplicationDbContext, Task> action)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }
}
