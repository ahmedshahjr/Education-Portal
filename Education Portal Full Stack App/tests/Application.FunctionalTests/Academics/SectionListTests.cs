using EducationPortal.Application.Academics.Queries.GetSections;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// The sections the registers can be taken for (EDP-33): an administrator sees the sections of their own school only, and a school
/// without the Attendance module is refused.
/// </summary>
public class SectionListTests : TestBase
{
    [Test]
    public async Task ShouldListTheSectionsOfTheSchoolByCampusAndNameAndNoOther()
    {
        var mine = await SetUpSchoolAsync("Section List Mine", "section-list-mine.localhost", ["Grade 5 - B", "Grade 5 - A"]);
        await SetUpSchoolAsync("Section List Theirs", "section-list-theirs.localhost", ["Other School A"]);
        TestApp.UseTenant(mine);

        var sections = await TestApp.SendAsync<IReadOnlyList<SectionListItemDto>>(new GetSectionsQuery());

        sections.Select(s => s.Name).ShouldBe(["Grade 5 - A", "Grade 5 - B"]);
    }

    [Test]
    public async Task ShouldRefuseTheSectionListWhenTheAttendanceModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Section List No Module", "section-list-no-module.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, "admin@section-list-no-module.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var refused = await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<SectionListItemDto>>(new GetSectionsQuery()));
        refused.ModuleCode.ShouldBe(ModuleCode.Attendance);
    }

    /// <summary>Adds a school with one class and a section per name, and signs in its administrator. Returns the school's id.</summary>
    private static async Task<int> SetUpSchoolAsync(string name, string domain, IReadOnlyList<string> sectionNames)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Attendance, ModuleCode.AcademicSetup]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var offering = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        foreach (var sectionName in sectionNames)
        {
            await TestApp.AddAsync(Section.Create(school.Id, campusId, offering.Id, sectionName));
        }

        return school.Id;
    }
}
