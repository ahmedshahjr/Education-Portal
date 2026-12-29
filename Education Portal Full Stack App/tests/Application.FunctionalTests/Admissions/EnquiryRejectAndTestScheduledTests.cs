using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// The EDP-28 status path: TestScheduled sits after Applied, and Rejected is a final status like Closed that needs a reason.
/// </summary>
public class EnquiryRejectAndTestScheduledTests : TestBase
{
    [Test]
    public async Task ShouldMoveAnEnquiryToTestScheduledAfterVisitScheduled()
    {
        var school = await SetUpSchoolAsync("Test Scheduled", "test-scheduled.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.VisitScheduled });
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.TestScheduled });

        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.TestScheduled);
    }

    [Test]
    public async Task ShouldRefuseMovingBackFromTestScheduled()
    {
        var school = await SetUpSchoolAsync("Test Scheduled Back", "test-scheduled-back.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.TestScheduled });

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Applied }));

        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.TestScheduled);
    }

    [Test]
    public async Task ShouldRefuseRejectingAnEnquiryWithoutAReason()
    {
        var school = await SetUpSchoolAsync("Reject No Reason", "reject-no-reason.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Rejected }));

        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.New);
    }

    [Test]
    public async Task ShouldRejectFromAnyOpenStepWithAReasonAndStopTheEnquiry()
    {
        var school = await SetUpSchoolAsync("Reject Saved", "reject-saved.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.TestScheduled });

        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Rejected, ClosingReason = "  Below the entrance mark  " });

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldBe(EnquiryStatus.Rejected);
        listed.ClosedAt.ShouldNotBeNull();
        await WithContextAsync(async context =>
            (await context.AdmissionEnquiries.SingleAsync(e => e.PublicId == enquiry)).ClosingReason.ShouldBe("Below the entrance mark"));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = "Again" }));
    }

    [Test]
    public async Task ShouldKeepRejectedEnquiriesOutOfTheDuplicateCheck()
    {
        var school = await SetUpSchoolAsync("Reject Duplicate", "reject-duplicate.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Rejected, ClosingReason = "Withdrawn" });

        // The same child and phone can enquire again once the old enquiry is rejected.
        var again = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        again.ShouldNotBe(Guid.Empty);
    }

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

    private static async Task<AdmissionEnquiryDto> ListedAsync(Guid id)
    {
        var list = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery());
        return list.Single(e => e.Id == id);
    }
}
