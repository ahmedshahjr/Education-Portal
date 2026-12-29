using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.Admissions.Queries.GetEnquiryDocuments;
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
/// Checklist documents received for an enquiry (EDP-29). Covers the status list, recording once, another school's document and
/// enquiry, a campus the user is not on, and a school without the Admissions module.
/// </summary>
public class EnquiryDocumentTests : TestBase
{
    [Test]
    public async Task ShouldShowWhatTheEnquiryHasReceivedAgainstTheChecklist()
    {
        var school = await SetUpSchoolAsync("Enquiry Documents", "enquiry-documents.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var birth = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550401", "Hala Ali"));
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = birth });

        var status = await TestApp.SendAsync<List<EnquiryDocumentStatusDto>>(new GetEnquiryDocumentsQuery { EnquiryId = enquiry });

        status.Select(s => s.Name).ShouldBe(["Birth certificate", "Previous school report"]);
        status.Select(s => s.Received).ShouldBe([true, false]);
        status[0].ReceivedAt.ShouldNotBeNull();
        status[1].ReceivedAt.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRecordADocumentOnceAndReturnTheSameRecord()
    {
        var school = await SetUpSchoolAsync("Enquiry Document Once", "enquiry-document-once.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var document = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Medical form", IsCritical = true });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550402", "Omar Ali"));

        var first = await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = document });
        var second = await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = document });

        second.ShouldBe(first);
    }

    [Test]
    public async Task ShouldNotRecordAnotherSchoolsDocument()
    {
        var two = await SetUpSchoolAsync("Enquiry Document Two", "enquiry-document-two.localhost");
        TestApp.UseTenant(two.Id);
        var documentOfTwo = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Passport copy", IsCritical = true });

        var one = await SetUpSchoolAsync("Enquiry Document One", "enquiry-document-one.localhost");
        var campus = await MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550403", "Sara Ali"));

        await Should.ThrowAsync<NotFoundException>(() =>
            TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = documentOfTwo }));
    }

    [Test]
    public async Task ShouldRefuseAnEnquiryOnACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Enquiry Document Unassigned", "enquiry-document-unassigned.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var document = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Transfer letter", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550404", "Layla Ali"));

        await TestApp.RunAsUserAsync(school.Id, "clerk@enquiry-document-unassigned.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() =>
            TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = document }));
    }

    [Test]
    public async Task ShouldRefuseTheChecklistWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Enquiry Document No Module", "enquiry-document-no-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@enquiry-document-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<List<EnquiryDocumentStatusDto>>(new GetEnquiryDocumentsQuery { EnquiryId = Guid.NewGuid() }));
    }

    [TestCase(EnquiryStatus.Closed)]
    [TestCase(EnquiryStatus.Rejected)]
    public async Task ShouldRefuseADocumentForAClosedOrRejectedEnquiry(EnquiryStatus finished)
    {
        var school = await SetUpSchoolAsync("Finished Documents", "finished-documents.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var document = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus, "+15555550409", "Sami Ali"));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = enquiry, Status = finished, ClosingReason = "Done" });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = document }));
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
