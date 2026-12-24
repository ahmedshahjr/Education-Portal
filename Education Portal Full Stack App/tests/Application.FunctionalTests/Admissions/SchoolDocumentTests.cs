using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Queries.GetSchoolDocuments;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Admissions;

/// <summary>
/// The school's admissions document checklist (EDP-29). Covers the list order and critical flag, a name listed once per school,
/// a name that is too long or blank, another school's list, and the denial case of a school without the Admissions module.
/// </summary>
public class SchoolDocumentTests : TestBase
{
    [Test]
    public async Task ShouldListTheChecklistByNameWithTheCriticalFlag()
    {
        var school = await SetUpSchoolAsync("Document Checklist", "document-checklist.localhost");
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Birth certificate", IsCritical = true });
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });

        var list = await TestApp.SendAsync<List<SchoolDocumentDto>>(new GetSchoolDocumentsQuery());

        list.Select(d => d.Name).ShouldBe(["Birth certificate", "Previous school report"]);
        list.Select(d => d.IsCritical).ShouldBe([true, false]);
    }

    [Test]
    public async Task ShouldRefuseTheSameNameTwiceInOneSchool()
    {
        var school = await SetUpSchoolAsync("Document Duplicate", "document-duplicate.localhost");
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Passport copy", IsCritical = true });

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = " Passport copy ", IsCritical = false }));
    }

    [Test]
    public async Task ShouldRefuseABlankOrTooLongName()
    {
        var school = await SetUpSchoolAsync("Document Validation", "document-validation.localhost");
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "   ", IsCritical = true }));
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = new string('x', SchoolDocument.NameMaxLength + 1), IsCritical = true }));
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsChecklist()
    {
        var two = await SetUpSchoolAsync("Document Two", "document-two.localhost");
        TestApp.UseTenant(two.Id);
        await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Medical form", IsCritical = true });

        var one = await SetUpSchoolAsync("Document One", "document-one.localhost");
        TestApp.UseTenant(one.Id);

        var list = await TestApp.SendAsync<List<SchoolDocumentDto>>(new GetSchoolDocumentsQuery());
        list.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheChecklistWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Document No Module", "document-no-module.localhost");
        await TestApp.RunAsUserAsync(school.Id, "admin@document-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() =>
            TestApp.SendAsync<List<SchoolDocumentDto>>(new GetSchoolDocumentsQuery()));
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
