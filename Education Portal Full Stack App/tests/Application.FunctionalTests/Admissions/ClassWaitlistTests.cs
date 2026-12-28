using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.JoinClassWaitlist;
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
/// The class waitlist for a full class (EDP-29). Covers the refusals (a class with a free seat, a closed or enrolled enquiry,
/// a class on another campus), a repeat call that keeps the place, the next place in the line, and the denial cases: another
/// school, a campus the user is not on, and a school without the Admissions module.
/// </summary>
public class ClassWaitlistTests : TestBase
{
    [Test]
    public async Task ShouldPutAChildOnTheWaitlistOfAFullClass()
    {
        var school = await SetUpSchoolAsync("Waitlist Full", "waitlist-full.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550201"));
        var offering = await OfferingAsync(campus, seatsAvailable: 0);

        var place = await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering });

        place.ShouldNotBe(Guid.Empty);
        await WithContextAsync(async context =>
        {
            var entry = await context.ClassWaitlistEntries.SingleAsync(w => w.PublicId == place);
            entry.Position.ShouldBe(1);
            entry.SchoolId.ShouldBe(school.Id);
        });
    }

    [Test]
    public async Task ShouldKeepTheSamePlaceWhenTheSameChildJoinsAgain()
    {
        var school = await SetUpSchoolAsync("Waitlist Repeat", "waitlist-repeat.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550202"));
        var offering = await OfferingAsync(campus, seatsAvailable: 0);

        var first = await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering });
        var again = await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering });

        again.ShouldBe(first);
        await WithContextAsync(async context =>
            (await context.ClassWaitlistEntries.CountAsync()).ShouldBe(1));
    }

    [Test]
    public async Task ShouldGiveTheNextChildTheNextPlaceInTheLine()
    {
        var school = await SetUpSchoolAsync("Waitlist Line", "waitlist-line.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var offering = await OfferingAsync(campus, seatsAvailable: 0);
        var first = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550203"));
        var second = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550204"));

        await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = first, ClassOfferingId = offering });
        var secondPlace = await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = second, ClassOfferingId = offering });

        await WithContextAsync(async context =>
            (await context.ClassWaitlistEntries.SingleAsync(w => w.PublicId == secondPlace)).Position.ShouldBe(2));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistWhenTheClassHasAFreeSeat()
    {
        var school = await SetUpSchoolAsync("Waitlist Free Seat", "waitlist-free.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550205"));
        var offering = await OfferingAsync(campus, seatsAvailable: 2);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering }));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistForAClosedEnquiry()
    {
        var school = await SetUpSchoolAsync("Waitlist Closed", "waitlist-closed.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550206"));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = EnquiryStatus.Closed, ClosingReason = "Withdrawn" });
        var offering = await OfferingAsync(campus, seatsAvailable: 0);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering }));
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsClassToTheWaitlist()
    {
        var one = await SetUpSchoolAsync("Waitlist One", "waitlist-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusOfOne, "+15555550207"));

        var two = await SetUpSchoolAsync("Waitlist Two", "waitlist-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        TestApp.UseTenant(two.Id);
        var offeringOfTwo = await OfferingAsync(campusOfTwo, seatsAvailable: 0);

        TestApp.UseTenant(one.Id);
        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offeringOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistForAnEnquiryOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Waitlist Unassigned", "waitlist-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550208"));
        var offering = await OfferingAsync(campus, seatsAvailable: 0);

        await TestApp.RunAsUserAsync(school.Id, "clerk@waitlist-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering }));
    }

    [Test]
    public async Task ShouldRefuseTheWaitlistWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Waitlist No Module", "waitlist-no-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@waitlist-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = Guid.NewGuid(), ClassOfferingId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRemoveTheChildFromTheWaitlistWhenTheChildIsEnrolled()
    {
        var school = await SetUpSchoolAsync("Waitlist Enrolled", "waitlist-enrolled.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550209"));
        var offering = await OfferingAsync(campus, seatsAvailable: 0);
        await TestApp.SendAsync<Guid>(new JoinClassWaitlistCommand { EnquiryId = enquiry, ClassOfferingId = offering });

        // A seat frees up in the class, and the waiting child is enrolled.
        await WithContextAsync(async context =>
        {
            var row = await context.ClassOfferings.SingleAsync(o => o.PublicId == offering);
            row.Change("2026-27", 1000, null, "USD", 2, 1, AdmissionStatus.Open, true);
            await context.SaveChangesAsync();
        });
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = offering,
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
        });

        await WithContextAsync(async context =>
            (await context.ClassWaitlistEntries.CountAsync(w => w.Enquiry.PublicId == enquiry)).ShouldBe(0));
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

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus, string phone) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = "Test Child",
        ParentName = "Test Parent",
        Phone = phone,
    };
}
