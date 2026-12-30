using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Households.Commands.CreateHousehold;
using EducationPortal.Application.Households.Commands.LinkStudentToHousehold;
using EducationPortal.Application.Households.Common;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentProfile;
using EducationPortal.Application.Academics.Commands.CreateSection;
using EducationPortal.Application.Accounting.Commands.EnsureDefaultChartOfAccounts;
using EducationPortal.Application.Accounting.Commands.PostFeePostings;
using EducationPortal.Application.Academics.Queries.GetClassSections;
using EducationPortal.Application.SchoolPublicPage.Common;
using EducationPortal.Application.SchoolPublicPage.Queries.GetClassOfferings;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentDirectory.Dtos;
using EducationPortal.Application.StudentDirectory.Queries.GetStudentDirectory;
using EducationPortal.Application.StudentImport.Commands.CommitStudentImport;
using EducationPortal.Application.StudentImport.Commands.PreviewStudentImport;
using EducationPortal.Application.StudentImport.Common;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportBatches;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportErrorReport;
using EducationPortal.Application.StudentImport.Queries.GetStudentImportTemplate;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;
using EducationPortal.Infrastructure.Data;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.StudentImport;

/// <summary>
/// The bulk student import (EDP-32): the preview, the atomic commit and the denial cases (another school, the Students
/// module off, a user without the Create right). A file with one bad row saves nothing.
/// </summary>
public class StudentImportTests : TestBase
{
    [Test]
    public async Task ShouldPreviewEveryValidRowWithoutSavingAny()
    {
        var school = await SetUpSchoolAsync("Import Preview", "import-preview.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Ahmed"));

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file });

        preview.TotalRows.ShouldBe(2);
        preview.ValidRows.ShouldBe(2);
        preview.Errors.ShouldBeEmpty();
        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldCreateEveryStudentWithTheirClassWhenTheFileIsValid()
    {
        var school = await SetUpSchoolAsync("Import Commit", "import-commit.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Ahmed"));

        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file });

        result.ImportedCount.ShouldBe(2);
        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        directory.Select(s => s.FirstName).OrderBy(n => n).ShouldBe(["Ali", "Sara"]);
        directory.ShouldAllBe(s => s.ClassApplied == "Class1");
    }

    [Test]
    public async Task ShouldSaveNothingWhenOneRowHasAnError()
    {
        var school = await SetUpSchoolAsync("Import All Or Nothing", "import-all-or-nothing.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var badRow = TestWorkbook.ValidRow("Omar", "Farooq");
        badRow[StudentImportColumns.DateOfBirth] = "15/09/2015";
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), badRow);

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file });
        preview.ValidRows.ShouldBe(1);
        preview.Errors.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.RowNumber.ShouldBe(3),
            e => e.Column.ShouldBe(StudentImportColumns.DateOfBirth));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));
        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldReportAWrongIdentityNumberTogetherWithTheRowsOtherErrors()
    {
        var school = await SetUpSchoolAsync("Import Identity", "import-identity.localhost");
        await BindCountryPackAsync(school.Id, "PK");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var badRow = TestWorkbook.ValidRow("Omar", "Farooq");
        badRow[StudentImportColumns.DateOfBirth] = "15/09/2015";
        badRow[StudentImportColumns.IdentityDocument] = nameof(IdentityDocumentType.Cnic);
        badRow[StudentImportColumns.IdentityNumber] = "12345";

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(badRow) });

        preview.Errors.Select(e => e.Column).ShouldBe([StudentImportColumns.DateOfBirth, StudentImportColumns.IdentityNumber], ignoreOrder: true);
    }

    private static async Task BindCountryPackAsync(int schoolId, string code)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.Schools.SingleAsync(s => s.Id == schoolId)).BindCountryPack(code, 1);
        await context.SaveChangesAsync();
    }

    [Test]
    public async Task ShouldRefuseTheImportWhenTheStudentJoiningPeriodIsLocked()
    {
        var school = await SetUpSchoolAsync("Import Locked", "import-locked.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.StudentsJoining, CutoffDate = DataLockRules.Today(TimeProvider.System) });
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"));

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new CommitStudentImportCommand { CampusId = campus, Content = file }));

        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        directory.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseACellThatStartsLikeAFormulaAndSaveNothing()
    {
        var school = await SetUpSchoolAsync("Import Formula", "import-formula.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var badRow = TestWorkbook.ValidRow("=HYPERLINK(\"http://example.invalid\")", "Farooq");
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), badRow);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));

        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        directory.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldReportAClassThatIsNotOfferedAtTheCampus()
    {
        var school = await SetUpSchoolAsync("Import No Class", "import-no-class.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan", className: "Class5"));

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file });

        preview.Errors.ShouldHaveSingleItem().Column.ShouldBe(StudentImportColumns.Class);
    }

    [Test]
    public async Task ShouldRefuseAnotherSchoolsCampus()
    {
        var one = await SetUpSchoolAsync("Import Isolation One", "import-iso-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        var two = await SetUpSchoolAsync("Import Isolation Two", "import-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"));

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campusOfOne, Content = file }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campusOfOne, Content = file }));
    }

    [Test]
    public async Task ShouldRefuseTheImportWhenTheStudentsModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Import Module Off", "import-module-off.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"));

        await SwitchModuleAsync(ModuleCode.Students, active: false);
        try
        {
            await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));
        }
        finally
        {
            await SwitchModuleAsync(ModuleCode.Students, active: true);
        }
    }

    [Test]
    public async Task ShouldRefuseTheImportAndTheTemplateToAUserWithoutTheRights()
    {
        var school = await SetUpSchoolAsync("Import No Right", "import-no-right.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "clerk@import-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"));

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<byte[]>(new GetStudentImportTemplateQuery()));
    }

    [Test]
    public async Task ShouldListAnImportedBatchWithItsCounts()
    {
        var school = await SetUpSchoolAsync("History Imported", "history-imported.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Ahmed"));

        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file });

        var history = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { CampusId = campus });
        history.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            b => b.BatchId.ShouldBe(result.BatchId),
            b => b.CampusId.ShouldBe(campus),
            b => b.TotalRows.ShouldBe(2),
            b => b.ImportedCount.ShouldBe(2),
            b => b.ErrorCount.ShouldBe(0),
            b => b.Outcome.ShouldBe(StudentImportOutcome.Imported));
    }

    [Test]
    public async Task ShouldKeepARefusedImportWithItsErrorReportForDownload()
    {
        var school = await SetUpSchoolAsync("History Refused", "history-refused.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var badRow = TestWorkbook.ValidRow("Omar", "Farooq");
        badRow[StudentImportColumns.DateOfBirth] = "15/09/2015";
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), badRow);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));

        var history = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery());
        var refused = history.ShouldHaveSingleItem();
        refused.Outcome.ShouldBe(StudentImportOutcome.Refused);
        refused.TotalRows.ShouldBe(2);
        refused.ImportedCount.ShouldBe(0);
        refused.ErrorCount.ShouldBe(1);

        var report = await TestApp.SendAsync<byte[]>(new GetStudentImportErrorReportQuery { BatchId = refused.BatchId });
        using var workbook = new XLWorkbook(new MemoryStream(report));
        var sheet = workbook.Worksheet(1);
        sheet.Cell(1, 1).GetString().ShouldBe("Row");
        sheet.Cell(2, 1).GetValue<int>().ShouldBe(3);
        sheet.Cell(2, 2).GetString().ShouldBe(StudentImportColumns.DateOfBirth);
        sheet.Cell(3, 1).IsEmpty().ShouldBeTrue();
    }

    [Test]
    public async Task ShouldFilterTheHistoryByOutcomeAndImportDate()
    {
        var school = await SetUpSchoolAsync("History Filters", "history-filters.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan")) });
        var badRow = TestWorkbook.ValidRow("Omar", "Farooq");
        badRow[StudentImportColumns.DateOfBirth] = "15/09/2015";
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(badRow) }));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var refused = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { Outcome = StudentImportOutcome.Refused });
        refused.ShouldHaveSingleItem().Outcome.ShouldBe(StudentImportOutcome.Refused);

        var today2 = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { ImportedFrom = today, ImportedTo = today });
        today2.Count.ShouldBe(2);

        var tomorrow = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { ImportedFrom = today.AddDays(1) });
        tomorrow.ShouldBeEmpty();

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { ImportedFrom = today.AddDays(1), ImportedTo = today }));
    }

    [Test]
    public async Task ShouldNameTheUserWhoUploadedEachImport()
    {
        var school = await SetUpSchoolAsync("History Uploader", "history-uploader.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan")) });

        var history = await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery());
        history.ShouldHaveSingleItem().UploadedBy.ShouldNotBeNullOrWhiteSpace();
    }

    [Test]
    public async Task ShouldHideAnotherSchoolsImportsAndReports()
    {
        var one = await SetUpSchoolAsync("History Isolation One", "history-iso-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        await ClassOfferingAsync(campusOfOne, ClassLevel.Class1);
        TestApp.UseTenant(one.Id);
        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campusOfOne, Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan")) });

        var two = await SetUpSchoolAsync("History Isolation Two", "history-iso-two.localhost");
        TestApp.UseTenant(two.Id);

        (await TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery())).ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<byte[]>(new GetStudentImportErrorReportQuery { BatchId = result.BatchId }));
    }

    [Test]
    public async Task ShouldRefuseTheHistoryAndReportsToAUserWithoutTheRights()
    {
        var school = await SetUpSchoolAsync("History No Right", "history-no-right.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await TestApp.RunAsUserAsync(school.Id, "viewer@history-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<IReadOnlyList<StudentImportBatchDto>>(new GetStudentImportBatchesQuery { CampusId = campus }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<byte[]>(new GetStudentImportErrorReportQuery { BatchId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldLinkAnImportedStudentToASiblingsHouseholdWhenThePhoneMatches()
    {
        var school = await SetUpSchoolAsync("Import Sibling", "import-sibling.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand
        {
            CampusId = campus,
            Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan")),
        });
        var ali = await PublicIdOfAsync("Ali");
        var household = await TestApp.SendAsync<Guid>(new CreateHouseholdCommand { Code = "HH-IMP1" });
        await TestApp.SendAsync(new LinkStudentToHouseholdCommand { HouseholdId = household, StudentId = ali, Reason = "Siblings" });

        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand
        {
            CampusId = campus,
            Content = TestWorkbook.Create(TestWorkbook.ValidRow("Sara", "Khan")),
        });

        result.HouseholdsLinked.ShouldBe(1);
        result.EnrolmentsCreated.ShouldBe(1);
        var sara = await PublicIdOfAsync("Sara");
        var linked = await HouseholdLinkOfAsync(school.Id, sara);
        linked.HouseholdId.ShouldNotBeNull();
        linked.HouseholdLinkReason.ShouldBe(SiblingHouseholdFinder.AutoLinkReason);
    }

    [Test]
    public async Task ShouldGiveTwoNewSiblingsInOneFileOneNewHousehold()
    {
        var school = await SetUpSchoolAsync("Import Same File", "import-same-file.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);

        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand
        {
            CampusId = campus,
            Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Khan")),
        });

        result.HouseholdsLinked.ShouldBe(2);
        var ali = await HouseholdLinkOfAsync(school.Id, await PublicIdOfAsync("Ali"));
        var sara = await HouseholdLinkOfAsync(school.Id, await PublicIdOfAsync("Sara"));
        ali.HouseholdId.ShouldNotBeNull();
        ali.HouseholdId.ShouldBe(sara.HouseholdId);
        ali.HouseholdLinkReason.ShouldBe(SiblingHouseholdFinder.AutoLinkReason);
    }

    [Test]
    public async Task ShouldGiveAnImportedChildAHouseholdAndAGuardian()
    {
        var school = await SetUpSchoolAsync("Import Guardian", "import-guardian.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);

        var result = await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand
        {
            CampusId = campus,
            Content = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan")),
        });

        result.HouseholdsLinked.ShouldBe(0);
        var profile = await TestApp.SendAsync<StudentProfileDto>(new GetStudentProfileQuery(await PublicIdOfAsync("Ali")));
        profile.HouseholdCode.ShouldNotBeNull();
        profile.Guardians.ShouldHaveSingleItem();
    }

    [Test]
    public async Task ShouldRefuseAFormulaCellEvenWhenItShowsAPlainResult()
    {
        var school = await SetUpSchoolAsync("Import Formula Cell", "import-formula-cell.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);

        // The cell's result is "Ali", its formula is not a plain value: the import must still refuse it.
        using var workbook = new XLWorkbook(new MemoryStream(TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"))));
        var sheet = workbook.Worksheet(1);
        var column = StudentImportColumns.All.ToList().IndexOf(StudentImportColumns.FirstName) + 1;
        sheet.Cell(2, column).FormulaA1 = "\"Ali\"";
        using var output = new MemoryStream();
        workbook.SaveAs(output);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = output.ToArray() }));

        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        directory.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheWholeFileWhenTheClassHasFewerFreeSeatsThanRows()
    {
        var school = await SetUpSchoolAsync("Import Seats", "import-seats.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingWithSeatsAsync(campus, seats: 1);
        TestApp.UseTenant(school.Id);
        var file = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Khan"));

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file });
        preview.ValidRows.ShouldBe(1);
        preview.Errors.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.RowNumber.ShouldBe(3),
            e => e.Column.ShouldBe(StudentImportColumns.Class));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));
        (await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery())).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldUseUpTheFreeSeatsSoALaterImportCannotOverfillTheClass()
    {
        var school = await SetUpSchoolAsync("Import Used Seats", "import-used-seats.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingWithSeatsAsync(campus, seats: 2);
        TestApp.UseTenant(school.Id);
        var first = TestWorkbook.Create(TestWorkbook.ValidRow("Ali", "Khan"), TestWorkbook.ValidRow("Sara", "Khan"));
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = first });

        var later = TestWorkbook.Create(TestWorkbook.ValidRow("Omar", "Farooq"));
        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = later });
        preview.Errors.ShouldHaveSingleItem().Column.ShouldBe(StudentImportColumns.Class);
    }

    [Test]
    public async Task ShouldKeepTheFilesAdmissionNumberAndIssueTheNextOnesAfterIt()
    {
        var school = await SetUpSchoolAsync("Import Numbers", "import-numbers.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var prefix = await AdmissionPrefixAsync(school.Id, campus);
        var kept = TestWorkbook.ValidRow("Ali", "Khan");
        kept[StudentImportColumns.AdmissionNumber] = $"{prefix}0007";

        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(kept, TestWorkbook.ValidRow("Sara", "Ahmed")) });

        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        directory.OrderBy(s => s.FirstName).Select(s => s.AdmissionNumber).ShouldBe([$"{prefix}0007", $"{prefix}0008"]);
    }

    [Test]
    public async Task ShouldRefuseAnAdmissionNumberThatIsTakenRepeatedOrOfAnotherCampus()
    {
        var school = await SetUpSchoolAsync("Import Taken", "import-taken.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var prefix = await AdmissionPrefixAsync(school.Id, campus);
        var first = TestWorkbook.ValidRow("Ali", "Khan");
        first[StudentImportColumns.AdmissionNumber] = $"{prefix}0001";
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(first) });

        var taken = TestWorkbook.ValidRow("Sara", "Ahmed");
        taken[StudentImportColumns.AdmissionNumber] = $"{prefix}0001";
        var once = TestWorkbook.ValidRow("Omar", "Farooq");
        once[StudentImportColumns.AdmissionNumber] = $"{prefix}0002";
        var repeated = TestWorkbook.ValidRow("Hina", "Malik");
        repeated[StudentImportColumns.AdmissionNumber] = $"{prefix}0002".ToLowerInvariant();
        var otherCampus = TestWorkbook.ValidRow("Zara", "Iqbal");
        otherCampus[StudentImportColumns.AdmissionNumber] = "ADM-9999-2026-0001";

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(taken, once, repeated, otherCampus) });

        preview.Errors.ShouldAllBe(e => e.Column == StudentImportColumns.AdmissionNumber);
        preview.Errors.Select(e => e.RowNumber).ShouldBe([2, 4, 5]);
    }

    [Test]
    public async Task ShouldNotCountAnotherSchoolsAdmissionNumbersAsTaken()
    {
        var one = await SetUpSchoolAsync("Import Numbers One", "import-numbers-one.localhost");
        var campusOfOne = await MainCampusPublicIdAsync(one.Id);
        await ClassOfferingAsync(campusOfOne, ClassLevel.Class1);
        TestApp.UseTenant(one.Id);
        var row = TestWorkbook.ValidRow("Ali", "Khan");
        row[StudentImportColumns.AdmissionNumber] = $"{await AdmissionPrefixAsync(one.Id, campusOfOne)}0001";
        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campusOfOne, Content = TestWorkbook.Create(row) });

        var two = await SetUpSchoolAsync("Import Numbers Two", "import-numbers-two.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await ClassOfferingAsync(campusOfTwo, ClassLevel.Class1);
        TestApp.UseTenant(two.Id);
        row[StudentImportColumns.AdmissionNumber] = $"{await AdmissionPrefixAsync(two.Id, campusOfTwo)}0001";

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campusOfTwo, Content = TestWorkbook.Create(row) });

        preview.Errors.ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldPutTheStudentInTheNamedSectionOfTheClass()
    {
        var school = await SetUpSchoolAsync("Import Section", "import-section.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var offering = (await TestApp.SendAsync<IReadOnlyList<ClassOfferingDto>>(new GetClassOfferingsQuery())).Single();
        await TestApp.SendAsync<Guid>(new CreateSectionCommand { ClassOfferingId = offering.Id, Name = "Blue" });
        var row = TestWorkbook.ValidRow("Ali", "Khan");
        row[StudentImportColumns.Section] = "blue";

        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(row) });

        var sections = await TestApp.SendAsync<IReadOnlyList<ClassSectionDto>>(new GetClassSectionsQuery { ClassOfferingId = offering.Id });
        sections.Single().StudentIds.ShouldBe([await PublicIdOfAsync("Ali")]);
    }

    [Test]
    public async Task ShouldRefuseASectionTheClassDoesNotHave()
    {
        var school = await SetUpSchoolAsync("Import No Section", "import-no-section.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var row = TestWorkbook.ValidRow("Ali", "Khan");
        row[StudentImportColumns.Section] = "Green";

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = TestWorkbook.Create(row) });

        preview.Errors.ShouldHaveSingleItem().Column.ShouldBe(StudentImportColumns.Section);
    }

    private static async Task<string> AdmissionPrefixAsync(int schoolId, Guid campus)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var code = await context.Campuses.Where(c => c.PublicId == campus).Select(c => c.Code).SingleAsync();
        return StudentAdmissionNumber.PrefixFor(code, DateTime.UtcNow.Year);
    }

    private static async Task ClassOfferingWithSeatsAsync(Guid campus, int seats) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = seats,
            SeatsAvailable = seats,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    [Test]
    public async Task ShouldOpenAnInvoiceForEachStudentWithArrearsAndPostItToEquity()
    {
        var school = await SetUpSchoolAsync("Import Arrears", "import-arrears.localhost", ModuleCode.Fees, ModuleCode.Accounting);
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var owing = TestWorkbook.ValidRow("Ali", "Khan");
        owing[StudentImportColumns.OpeningArrears] = "1500.50";
        var file = TestWorkbook.Create(owing, TestWorkbook.ValidRow("Sara", "Ahmed"));

        await TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file });
        await TestApp.SendAsync<int>(new EnsureDefaultChartOfAccountsCommand());
        await TestApp.SendAsync<PostFeePostingsResult>(new PostFeePostingsCommand { Now = DateTimeOffset.UtcNow });

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var invoice = await context.FeeInvoices.AsNoTracking().SingleAsync();
        invoice.ShouldSatisfyAllConditions(
            i => i.IsOpeningBalance.ShouldBeTrue(),
            i => i.Balance.ShouldBe(1500.50m),
            i => i.DueDate.ShouldBeLessThan(DateOnly.FromDateTime(DateTime.UtcNow)));
        var credited = await (
            from entry in context.JournalEntries.AsNoTracking()
            from line in entry.Lines
            join account in context.LedgerAccounts.AsNoTracking() on line.LedgerAccountId equals account.Id
            where line.Credit > 0m
            select account.Code).ToListAsync();
        credited.ShouldBe(["3101"]);
    }

    [Test]
    public async Task ShouldRefuseArrearsWithoutTheFeesModuleOrWithABadAmount()
    {
        var school = await SetUpSchoolAsync("Import No Fees", "import-no-fees.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ClassOfferingAsync(campus, ClassLevel.Class1);
        TestApp.UseTenant(school.Id);
        var owing = TestWorkbook.ValidRow("Ali", "Khan");
        owing[StudentImportColumns.OpeningArrears] = "100";
        var badAmount = TestWorkbook.ValidRow("Sara", "Ahmed");
        badAmount[StudentImportColumns.OpeningArrears] = "10.555";
        var file = TestWorkbook.Create(owing, badAmount);

        var preview = await TestApp.SendAsync<StudentImportPreviewDto>(new PreviewStudentImportCommand { CampusId = campus, Content = file });

        preview.ValidRows.ShouldBe(0);
        preview.Errors.Select(e => e.Column).ShouldBe([StudentImportColumns.OpeningArrears, StudentImportColumns.OpeningArrears]);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<StudentImportCommitDto>(new CommitStudentImportCommand { CampusId = campus, Content = file }));
    }

    private static async Task<Guid> PublicIdOfAsync(string firstName)
    {
        var directory = await TestApp.SendAsync<IReadOnlyList<StudentDirectoryItemDto>>(new GetStudentDirectoryQuery());
        return directory.Single(s => s.FirstName == firstName).Id;
    }

    private static async Task<StudentProfile> HouseholdLinkOfAsync(int schoolId, Guid studentPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var person = await context.UserDetails.AsNoTracking().SingleAsync(u => u.PublicId == studentPublicId);
        return await context.StudentProfiles.AsNoTracking().SingleAsync(s => s.UserDetailsId == person.Id);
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

    private static async Task ClassOfferingAsync(Guid campus, ClassLevel level) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = level,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    /// <summary>A school with the Students and Academic setup modules and an administrator who may act on every campus.</summary>
    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, params ModuleCode[] extraModules)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, .. extraModules]);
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
