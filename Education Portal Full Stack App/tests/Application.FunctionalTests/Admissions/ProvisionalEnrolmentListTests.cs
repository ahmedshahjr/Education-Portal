using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.Admissions.Common;
using EducationPortal.Application.Admissions.Queries.GetAdmissionEnquiries;
using EducationPortal.Application.Admissions.Queries.GetProvisionalEnrolments;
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
/// The provisional children of a campus with their document deadlines (EDP-29). Covers a provisional child listed with its
/// deadline, a fully documented child not listed, another school's campus, a campus the user is not on, and a school without
/// the Admissions module.
/// </summary>
public class ProvisionalEnrolmentListTests : TestBase
{
    [Test]
    public async Task ShouldListAProvisionalChildWithTheDeadlineForMissingDocuments()
    {
        var school = await SetUpSchoolAsync("Provisional List", "provisional-list.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        var until = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = offering.PublicId,
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
            ProvisionalUntil = until,
        });

        var list = await TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campus });

        list.Count.ShouldBe(1);
        list[0].StudentName.ShouldBe("Test Child");
        list[0].ProvisionalUntil.ShouldBe(until);
        list[0].IsOverdue.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldNotListAFullyDocumentedChild()
    {
        var school = await SetUpSchoolAsync("Provisional Documented", "provisional-documented.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var report = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = report });
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand { EnquiryId = enquiry, ClassOfferingId = offering.PublicId, FirstName = "Test", LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567" });

        var list = await TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campus });

        list.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsCampus()
    {
        var two = await SetUpSchoolAsync("Provisional Two", "provisional-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);

        var one = await SetUpSchoolAsync("Provisional One", "provisional-one.localhost");
        TestApp.UseTenant(one.Id);

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campusOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Provisional Unassigned", "provisional-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@provisional-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campus }));
    }

    [Test]
    public async Task ShouldRefuseTheListWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Provisional No Module", "provisional-no-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@provisional-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldDropAChildFromTheListOnceTheMissingDocumentArrives()
    {
        var school = await SetUpSchoolAsync("Provisional Arrived", "provisional-arrived.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var report = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(campus, seatsAvailable: 2);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = offering.PublicId,
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
            ProvisionalUntil = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30),
        });
        (await TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campus })).Count.ShouldBe(1);

        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = report });

        (await TestApp.SendAsync<List<ProvisionalEnrolmentDto>>(new GetProvisionalEnrolmentsQuery { CampusId = campus })).ShouldBeEmpty();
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

    private static async Task<ClassOfferingRef> ClassOfferingAsync(Guid campus, int seatsAvailable)
    {
        var publicId = await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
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

        ClassOfferingRef reference = default!;
        await WithContextAsync(async context =>
        {
            var offering = await context.ClassOfferings.SingleAsync(o => o.PublicId == publicId);
            reference = new ClassOfferingRef(offering.Id, offering.PublicId);
        });
        return reference;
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

    private sealed record ClassOfferingRef(int Id, Guid PublicId);
}
