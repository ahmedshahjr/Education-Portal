using EducationPortal.Application.Admissions.Commands.AddEnquiryFollowUp;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.RequestCampusVisit;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiry;
using EducationPortal.Application.Admissions.Queries.GetEnquiryFollowUps;
using EducationPortal.Application.Admissions.Queries.GetEnquiryVisits;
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
/// The detail view of an enquiry (EDP-28): its follow-up timeline and its campus visits. Each read is tested for the valid
/// case and the denial cases: another school's enquiry, a campus the user is not assigned to, and the Admissions module off.
/// </summary>
public class EnquiryTimelineTests : TestBase
{
    [Test]
    public async Task ShouldListFollowUpsNewestFirst()
    {
        var school = await SetUpSchoolAsync("Timeline Follow", "timeline-follow.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        // A whole-second instant: PostgreSQL stores microseconds, so a clock reading would not round-trip exactly.
        var now = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Call, Note = "Left a voicemail", OccurredAt = now.AddDays(-2) });
        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = id, Kind = FollowUpKind.Email, Note = "Sent the prospectus", OccurredAt = now.AddDays(-1) });

        var followUps = await TestApp.SendAsync<IReadOnlyList<EnquiryFollowUpDto>>(new GetEnquiryFollowUpsQuery { EnquiryId = id });
        followUps.Select(f => f.Kind).ShouldBe([FollowUpKind.Email, FollowUpKind.Call]);
        followUps.Select(f => f.Note).ShouldBe(["Sent the prospectus", "Left a voicemail"]);
        followUps[0].OccurredAt.ShouldBe(now.AddDays(-1));
    }

    [Test]
    public async Task ShouldListVisitsOfTheEnquiryWithTheirCampusAndStatus()
    {
        var school = await SetUpSchoolAsync("Timeline Visit", "timeline-visit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync<Guid>(new RequestCampusVisitCommand { EnquiryId = id, CampusId = campus, ScheduledAt = DateTimeOffset.UtcNow.AddDays(3) });
        await TestApp.SendAsync<Guid>(new RequestCampusVisitCommand { EnquiryId = id, CampusId = campus, ScheduledAt = DateTimeOffset.UtcNow.AddDays(5) });

        var visits = await TestApp.SendAsync<IReadOnlyList<CampusVisitDto>>(new GetEnquiryVisitsQuery { EnquiryId = id });
        visits.Count.ShouldBe(2);
        visits[0].ScheduledAt.ShouldBeGreaterThan(visits[1].ScheduledAt);
        visits.ShouldAllBe(v => v.CampusId == campus && v.Status == VisitStatus.Requested && v.Notes == null);
    }

    [Test]
    public async Task ShouldReadOneEnquiryByItsId()
    {
        var school = await SetUpSchoolAsync("Timeline Single", "timeline-single.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync<Guid>(PhoneEnquiry(campus) with { ChildName = "Other Child" });

        var enquiry = await TestApp.SendAsync<AdmissionEnquiryDto>(new GetAdmissionEnquiryQuery { EnquiryId = id });

        enquiry.ShouldSatisfyAllConditions(
            e => e.Id.ShouldBe(id),
            e => e.CampusId.ShouldBe(campus),
            e => e.CampusName.ShouldNotBeNullOrWhiteSpace(),
            e => e.ChildName.ShouldBe("Test Child"),
            e => e.Status.ShouldBe(EnquiryStatus.New));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<AdmissionEnquiryDto>(new GetAdmissionEnquiryQuery { EnquiryId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldReturnEmptyListsForAnEnquiryWithNoFollowUpsOrVisits()
    {
        var school = await SetUpSchoolAsync("Timeline Empty", "timeline-empty.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));

        (await TestApp.SendAsync<IReadOnlyList<EnquiryFollowUpDto>>(new GetEnquiryFollowUpsQuery { EnquiryId = id })).ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<CampusVisitDto>>(new GetEnquiryVisitsQuery { EnquiryId = id })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsFollowUpsOrVisits()
    {
        var two = await SetUpSchoolAsync("Timeline Two", "timeline-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var enquiryOfTwo = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfTwo));
        await TestApp.SendAsync(new AddEnquiryFollowUpCommand { EnquiryId = enquiryOfTwo, Kind = FollowUpKind.Note, Note = "Private note" });

        var one = await SetUpSchoolAsync("Timeline One", "timeline-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryFollowUpDto>>(new GetEnquiryFollowUpsQuery { EnquiryId = enquiryOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<IReadOnlyList<CampusVisitDto>>(new GetEnquiryVisitsQuery { EnquiryId = enquiryOfTwo }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<AdmissionEnquiryDto>(new GetAdmissionEnquiryQuery { EnquiryId = enquiryOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseFollowUpsAndVisitsOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Timeline Unassigned", "timeline-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var id = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.RunAsUserAsync(school.Id, "clerk@timeline-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryFollowUpDto>>(new GetEnquiryFollowUpsQuery { EnquiryId = id }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<CampusVisitDto>>(new GetEnquiryVisitsQuery { EnquiryId = id }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<AdmissionEnquiryDto>(new GetAdmissionEnquiryQuery { EnquiryId = id }));
    }

    [Test]
    public async Task ShouldRefuseTheDetailReadsWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Timeline Module Off", "timeline-module-off.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@timeline-module-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<EnquiryFollowUpDto>>(new GetEnquiryFollowUpsQuery { EnquiryId = Guid.NewGuid() }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<CampusVisitDto>>(new GetEnquiryVisitsQuery { EnquiryId = Guid.NewGuid() }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<AdmissionEnquiryDto>(new GetAdmissionEnquiryQuery { EnquiryId = Guid.NewGuid() }));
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
