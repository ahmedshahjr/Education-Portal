using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.JoinClassWaitlist;
using EducationPortal.Application.Admissions.Queries.GetClassWaitlist;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// The waitlist of a class, read by staff (EDP-29). Covers the line order, an empty list, and the denial cases: another
/// school's class, a campus the user is not on, and a school without the Admissions module.
/// </summary>
public class ClassWaitlistListTests : TestBase
{
    [Test]
    public async Task ShouldListTheWaitlistInLineOrder()
    {
        var school = await SetUpSchoolAsync("Waitlist List", "waitlist-list.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await OfferingAsync(campus, seatsAvailable: 0);
        var first = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550301", "Sara Ali"));
        var second = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550302", "Omar Ali"));
        await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = second, ClassOfferingId = offering });
        await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = first, ClassOfferingId = offering });

        var list = await TestApp.SendAsync<IReadOnlyList<ClassWaitlistEntryDto>>(new GetClassWaitlistQuery { ClassOfferingId = offering });

        list.Select(e => e.EnquiryId).ShouldBe([second, first]);
        list.Select(e => e.Position).ShouldBe([1, 2]);
    }

    [Test]
    public async Task ShouldListNothingForAClassWithNoWaitlist()
    {
        var school = await SetUpSchoolAsync("Waitlist Empty List", "waitlist-empty-list.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await OfferingAsync(campus, seatsAvailable: 2);

        var list = await TestApp.SendAsync<IReadOnlyList<ClassWaitlistEntryDto>>(new GetClassWaitlistQuery { ClassOfferingId = offering });

        list.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsWaitlist()
    {
        var two = await SetUpSchoolAsync("Waitlist List Two", "waitlist-list-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var offeringOfTwo = await OfferingAsync(campusOfTwo, seatsAvailable: 0);

        var one = await SetUpSchoolAsync("Waitlist List One", "waitlist-list-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<IReadOnlyList<ClassWaitlistEntryDto>>(new GetClassWaitlistQuery { ClassOfferingId = offeringOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistOfAClassOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Waitlist List Unassigned", "waitlist-list-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await OfferingAsync(campus, seatsAvailable: 0);

        await TestApp.RunAsUserAsync(school.Id, "clerk@waitlist-list-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<IReadOnlyList<ClassWaitlistEntryDto>>(new GetClassWaitlistQuery { ClassOfferingId = offering }));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistListWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Waitlist List No Module", "waitlist-list-no-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@waitlist-list-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<IReadOnlyList<ClassWaitlistEntryDto>>(new GetClassWaitlistQuery { ClassOfferingId = Guid.NewGuid() }));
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

    private static async Task<Guid> OfferingAsync(Guid campus, int seatsAvailable) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 2,
            SeatsAvailable = seatsAvailable,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus, string phone, string childName) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = childName,
        ParentName = "Test Parent",
        Phone = phone,
    };
}
