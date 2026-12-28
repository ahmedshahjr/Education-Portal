using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.RequestCampusVisit;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// Admission enquiries funnel (EDP-28, T-006.1). Each use case is tested for a valid case, a rejected case and the denial
/// cases: the Admissions module off, another school's campus, and a campus the user is not assigned to.
/// </summary>
public class AdmissionEnquiryTests : TestBase
{
    [Test]
    public async Task ShouldRecordAPhoneEnquiryAndListItOnItsCampus()
    {
        var school = await SetUpSchoolAsync("Enquiry One", "enquiry-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        var list = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery());
        var enquiry = list.Single(e => e.Id == id);
        enquiry.CampusId.ShouldBe(campus);
        enquiry.Status.ShouldBe(EnquiryStatus.New);
        enquiry.Channel.ShouldBe(EnquiryChannel.Phone);
    }

    [Test]
    public async Task ShouldRefuseAnOnlineEnquiryRecordedByStaff()
    {
        var school = await SetUpSchoolAsync("Enquiry Channel", "enquiry-channel.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        var command = PhoneEnquiry(campus) with { Channel = EnquiryChannel.Online };
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(command));
    }

    [Test]
    public async Task ShouldMoveAnEnquiryForwardOnlyAndRefuseGoingBack()
    {
        var school = await SetUpSchoolAsync("Enquiry Status", "enquiry-status.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = id, Status = EnquiryStatus.Contacted });
        await Should.ThrowAsync<InvalidOperationException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = id, Status = EnquiryStatus.New }));

        var enquiry = await ListedAsync(id);
        enquiry.Status.ShouldBe(EnquiryStatus.Contacted);
        enquiry.ContactedAt.ShouldNotBeNull();
    }

    [Test]
    public async Task ShouldRecordAFollowUpAndBookAVisitInTheFuture()
    {
        var school = await SetUpSchoolAsync("Enquiry Visit", "enquiry-visit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Call, Note = "Left a voicemail" });
        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => TestApp.SendAsync<Guid>(new RequestCampusVisitCommand
        {
            EnquiryId = id,
            CampusId = campus,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(-1),
        }));
        await TestApp.SendAsync<Guid>(new RequestCampusVisitCommand
        {
            EnquiryId = id,
            CampusId = campus,
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(3),
        });
    }

    [Test]
    public async Task ShouldRefuseTheFunnelWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Enquiry Module Off", "enquiry-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@enquiry-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery()));
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsEnquiry()
    {
        var two = await SetUpSchoolAsync("Enquiry Two", "enquiry-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfTwo));

        var one = await SetUpSchoolAsync("Enquiry One Isolation", "enquiry-iso-one.localhost");
        TestApp.UseTenant(one.Id);

        var visible = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery());
        visible.ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiryOfTwo, Status = EnquiryStatus.Contacted }));
    }

    [Test]
    public async Task ShouldRefuseAnEnquiryOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Enquiry Unassigned", "enquiry-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@enquiry-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<Guid>(PhoneEnquiry(campus)));
    }

    [Test]
    public async Task ShouldSearchByChildNameParentNameOrPhoneIgnoringCase()
    {
        var school = await SetUpSchoolAsync("Enquiry Search", "enquiry-search.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var amina = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus) with { ChildName = "Amina Khan", ParentName = "Sara Khan", Phone = "+15555550111" });
        var omar = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus) with { ChildName = "Omar Ali", ParentName = "Hina Ali", Phone = "+15555550222" });

        var byChild = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Search = "aMINa" });
        byChild.Select(e => e.Id).ShouldBe([amina]);

        var byParent = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Search = "hina ali" });
        byParent.Select(e => e.Id).ShouldBe([omar]);

        var byPhone = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Search = "550111" });
        byPhone.Select(e => e.Id).ShouldBe([amina]);

        var none = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Search = "no such name" });
        none.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldCombineChannelGradeStatusAndSubmittedDateFilters()
    {
        var school = await SetUpSchoolAsync("Enquiry Filters", "enquiry-filters.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var phone = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var walkIn = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus) with
        {
            Channel = EnquiryChannel.InPerson,
            Level = ClassLevel.Class2,
            Phone = "+15555550333",
        });
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = phone, Status = EnquiryStatus.Contacted });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var inPerson = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Channel = EnquiryChannel.InPerson });
        inPerson.Select(e => e.Id).ShouldBe([walkIn]);

        var grade1 = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Level = ClassLevel.Class1 });
        grade1.Select(e => e.Id).ShouldBe([phone]);

        var contacted = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { Status = EnquiryStatus.Contacted });
        contacted.Select(e => e.Id).ShouldBe([phone]);

        var campusOnly = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { CampusId = campus, Channel = EnquiryChannel.Phone });
        campusOnly.Select(e => e.Id).ShouldBe([phone]);

        var todayOnly = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { SubmittedFrom = today, SubmittedTo = today });
        todayOnly.Count.ShouldBe(2);

        var yesterday = await TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(new GetAdmissionEnquiriesQuery { SubmittedTo = today.AddDays(-1) });
        yesterday.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAnInvertedDateRangeAndAnOverlongSearch()
    {
        var school = await SetUpSchoolAsync("Enquiry Validation", "enquiry-validation.localhost");
        TestApp.UseTenant(school.Id);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(
            new GetAdmissionEnquiriesQuery { SubmittedFrom = today, SubmittedTo = today.AddDays(-1) }));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<AdmissionEnquiryDto>>(
            new GetAdmissionEnquiriesQuery { Search = new string('x', GetAdmissionEnquiriesQuery.SearchMaxLength + 1) }));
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
}
