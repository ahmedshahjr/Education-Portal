using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryAssessmentResult;
using EducationPortal.Application.Admissions.Commands.RequestCampusVisit;
using EducationPortal.Application.Admissions.Commands.ScheduleEnquiryAssessment;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>A closed or rejected enquiry is terminal: nothing more is written to it (EDP-28).</summary>
public class FinishedEnquiryWriteTests : TestBase
{
    [TestCase(EnquiryStatus.Closed)]
    [TestCase(EnquiryStatus.Rejected)]
    public async Task ShouldRefuseAFollowUpAVisitAndAResult(EnquiryStatus finished)
    {
        var school = await TestApp.AddSchoolAsync("Finished Writes", "finished-writes.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, "admin@finished-writes.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        var enquiry = await TestApp.SendAsync<Guid>(new CreateAdmissionEnquiryCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            Channel = EnquiryChannel.Phone,
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
            ChildName = "Test Child",
            ParentName = "Test Parent",
            Phone = "+15555550100",
        });
        var assessment = await TestApp.SendAsync<Guid>(new ScheduleEnquiryAssessmentCommand
        {
            EnquiryId = enquiry,
            Kind = AssessmentKind.Test,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            MaxMarks = 50,
        });
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = finished, ClosingReason = "Done" });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = enquiry, Kind = FollowUpKind.Call, Note = "Late call" }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new RequestCampusVisitCommand
        {
            EnquiryId = enquiry,
            CampusId = campus,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(3),
        }));
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync(new RecordEnquiryAssessmentResultCommand { AssessmentId = assessment, Score = 10 }));

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.EnquiryFollowUps.CountAsync()).ShouldBe(0);
        (await context.CampusVisits.CountAsync()).ShouldBe(0);
        (await context.EnquiryAssessments.SingleAsync()).Score.ShouldBeNull();
    }

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
