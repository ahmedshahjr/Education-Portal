using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.SetEnrolmentRollNumber;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.ExportStudentDirectory;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentDirectory;

/// <summary>
/// The directory filters and the audited CSV export (EDP-30, listing part). Covers the filters and search over admission number,
/// roll number and guardian phone, the columns, the CSV layout, and the denial cases: another school's campus, the Export right
/// missing, and the Students module off.
/// </summary>
public class StudentDirectoryExportTests : TestBase
{
    private const string Header =
        "Admission number,First name,Middle name,Last name,Gender,Status,Class applied,Admission date,Campus,Academic year,Roll number,Guardian phone";

    [Test]
    public async Task ShouldFilterByStatusGenderAndAcademicYear()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Filter School", "filter-school.localhost");
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await StudentDirectoryTests.AdmitAsync("Ali", "Khan");
        await StudentDirectoryTests.EnrolAsync(ali, await StudentDirectoryTests.ClassOfferingAsync(campus));

        (await ListAsync(new GetStudentDirectoryQuery { Status = StudentStatus.Active })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { Status = StudentStatus.Withdrawn })).ShouldBeEmpty();
        (await ListAsync(new GetStudentDirectoryQuery { Gender = Gender.Female })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { Gender = Gender.Male })).ShouldBeEmpty();
        (await ListAsync(new GetStudentDirectoryQuery { AcademicYear = "2026-27" })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { AcademicYear = "2025-26" })).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldFindByAdmissionNumberRollNumberAndGuardianPhoneAndShowTheColumns()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Columns School", "columns-school.localhost");
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await StudentDirectoryTests.AdmitAsync("Ali", "Khan");
        var enrolment = await TestApp.SendAsync<Guid>(new EnrolStudentCommand
        {
            StudentId = ali,
            ClassOfferingId = await StudentDirectoryTests.ClassOfferingAsync(campus),
        });
        await TestApp.SendAsync(new SetEnrolmentRollNumberCommand { EnrolmentId = enrolment, RollNumber = "R-17" });
        await AssignAdmissionNumberAsync(ali, "ADM-0001-2026-0042");

        (await ListAsync(new GetStudentDirectoryQuery { Search = "2026-0042" })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { Search = "r-17" })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { Search = "5550100" })).Select(s => s.Id).ShouldBe([ali]);
        (await ListAsync(new GetStudentDirectoryQuery { Search = "no-such-student" })).ShouldBeEmpty();

        var row = (await ListAsync(new GetStudentDirectoryQuery())).Single();
        row.AdmissionNumber.ShouldBe("ADM-0001-2026-0042");
        row.RollNumber.ShouldBe("R-17");
        row.AcademicYear.ShouldBe("2026-27");
        row.CampusName.ShouldNotBeNullOrWhiteSpace();
        row.Status.ShouldBe(StudentStatus.Active);
        row.Gender.ShouldBe(Gender.Female);
    }

    [Test]
    public async Task ShouldExportTheCampusAsCsvWithTheSameColumns()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Export School", "export-school.localhost");
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var ali = await StudentDirectoryTests.AdmitAsync("Ali", "Khan");
        await StudentDirectoryTests.EnrolAsync(ali, await StudentDirectoryTests.ClassOfferingAsync(campus));
        await AssignAdmissionNumberAsync(ali, "ADM-0001-2026-0042");

        var export = await TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery(new GetStudentDirectoryQuery { CampusId = campus }));

        export.FileName.ShouldEndWith(".csv");
        var lines = export.Csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')).ToList();
        lines.Count.ShouldBe(2);
        lines[0].ShouldBe(Header);
        lines[1].ShouldContain("ADM-0001-2026-0042,Ali,");
        lines[1].ShouldContain(",Female,Active,Class 1,");
        // A leading plus sign is escaped so a spreadsheet does not read the phone number as a formula.
        lines[1].ShouldEndWith(",'+15555550100");
    }

    [Test]
    public async Task ShouldRefuseTheExportWithoutTheExportRight()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Export No Right", "export-no-right.localhost");
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await StudentDirectoryTests.EnrolAsync(await StudentDirectoryTests.AdmitAsync("Ali", "Khan"), await StudentDirectoryTests.ClassOfferingAsync(campus));

        // A teacher with the View right on the Students module but not Export.
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@export-no-right.localhost", TestApp.AdministratorPassword, []);
        await StudentDirectoryTests.GiveViewRightAndMainCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery(new GetStudentDirectoryQuery { CampusId = campus })));
    }

    [Test]
    public async Task ShouldRefuseTheExportOfAnotherSchoolsCampus()
    {
        var mine = await StudentDirectoryTests.SetUpSchoolAsync("Export Mine", "export-mine.localhost");
        var other = await StudentDirectoryTests.SetUpSchoolAsync("Export Other", "export-other.localhost");
        var otherCampus = await StudentDirectoryTests.MainCampusPublicIdAsync(other.Id);
        TestApp.UseTenant(mine.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery(new GetStudentDirectoryQuery { CampusId = otherCampus })));
    }

    [Test]
    public async Task ShouldRefuseTheExportWhenTheStudentsModuleIsOff()
    {
        var school = await StudentDirectoryTests.SetUpSchoolAsync("Export Module Off", "export-module-off.localhost");
        var campus = await StudentDirectoryTests.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await SwitchModuleAsync(ModuleCode.Students, active: false);
        try
        {
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<StudentDirectoryExportDto>(new ExportStudentDirectoryQuery(new GetStudentDirectoryQuery { CampusId = campus })));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Students, active: true);
        }
    }

    private static async Task<IReadOnlyList<StudentDirectoryItemDto>> ListAsync(GetStudentDirectoryQuery query) =>
        await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(query);

    private static async Task AssignAdmissionNumberAsync(Guid student, string number)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = await context.UserDetails.SingleAsync(u => u.PublicId == student);
        person.AssignAdmissionNumber(number);
        await context.SaveChangesAsync();
    }

    private static async Task SwitchModuleAsync(ModuleCode code, bool active)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var module = await context.Modules.SingleAsync(m => m.Code == code);
        if (active) module.Activate(); else module.Deactivate();
        await context.SaveChangesAsync();
    }
}
