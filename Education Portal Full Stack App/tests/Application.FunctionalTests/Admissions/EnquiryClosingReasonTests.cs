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
/// Closing an admission enquiry needs a reason (EDP-29, the rejection reason). Covers the refusal without a reason, a reason
/// that is too long, a saved reason, and an ordinary status change that needs no reason.
/// </summary>
public class EnquiryClosingReasonTests : TestBase
{
    [Test]
    public async Task ShouldRefuseClosingAnEnquiryWithoutAReasonAndChangeNothing()
    {
        var school = await SetUpSchoolAsync("Close No Reason", "close-no-reason.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed }));

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldBe(EnquiryStatus.New);
        listed.ClosedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAClosingReasonLongerThanTheLimit()
    {
        var school = await SetUpSchoolAsync("Close Long Reason", "close-long-reason.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var tooLong = new string('x', AdmissionEnquiry.ClosingReasonMaxLength + 1);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = tooLong }));
    }

    [Test]
    public async Task ShouldSaveTheReasonWhenAnEnquiryIsClosed()
    {
        var school = await SetUpSchoolAsync("Close Saved Reason", "close-saved-reason.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = "  No place in the year  " });

        var listed = await ListedAsync(enquiry);
        listed.Status.ShouldBe(EnquiryStatus.Closed);
        await WithContextAsync(async context =>
            (await context.AdmissionEnquiries.SingleAsync(e => e.PublicId == enquiry)).ClosingReason.ShouldBe("No place in the year"));
    }

    [Test]
    public async Task ShouldNotAskForAReasonWhenTheStatusIsOnlyMovedForward()
    {
        var school = await SetUpSchoolAsync("Close Not Needed", "close-not-needed.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Contacted });

        (await ListedAsync(enquiry)).Status.ShouldBe(EnquiryStatus.Contacted);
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
