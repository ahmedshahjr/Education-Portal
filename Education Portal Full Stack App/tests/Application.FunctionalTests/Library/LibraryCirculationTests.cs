using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Library.Commands.AddLibraryBook;
using EducationPortal.Application.Library.Commands.IssueLibraryLoan;
using EducationPortal.Application.Library.Commands.ReturnLibraryLoan;
using EducationPortal.Application.Library.Commands.SettleLibraryFine;
using EducationPortal.Application.Library.Commands.WriteOffLibraryCopy;
using EducationPortal.Application.Library.Queries.GetLibraryCatalog;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Library;

/// <summary>
/// Library catalogue and circulation (EDP-67): loan limits, the overdue fine and its cap, the overdue block on the next loan, the
/// Principal's write-off, the Library exit gate, and the denial cases (another school, a disabled module).
/// </summary>
public class LibraryCirculationTests : TestBase
{
    [Test]
    public async Task ShouldLendAndReturnACopyOnTimeWithNoFine()
    {
        var school = await SetUpSchoolAsync("Library Time", "library-time.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Zain", UserType.Student);
        await AddBookAsync(campus, "BK-100");

        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-100", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        var catalog = await CatalogAsync(campus);
        catalog.OpenLoans.Single().Barcode.ShouldBe("BK-100");
        catalog.Books.Single().AvailableCopies.ShouldBe(0);

        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-100" });
        fine.ShouldBe(0m);
        (await CatalogAsync(campus)).Books.Single().AvailableCopies.ShouldBe(1);
    }

    [Test]
    public async Task ShouldSettleAnOverdueFineAtTheCounterOnlyOnce()
    {
        var school = await SetUpSchoolAsync("Library Counter", "library-counter.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Hana", UserType.Student);
        await AddBookAsync(campus, "BK-300");

        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-300", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-300", DateTime.UtcNow.AddDays(-5));
        var charged = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-300" });
        charged.ShouldBe(5m);

        var settled = await TestApp.SendAsync<decimal>(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-300" });
        settled.ShouldBe(5m);

        // A paid fine cannot be paid again.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<decimal>(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-300" }));
    }

    [Test]
    public async Task ShouldRefuseSettlingWhenTheCopyIsOpenOrTheReturnWasOnTime()
    {
        var school = await SetUpSchoolAsync("Library Counter Refuse", "library-counter-refuse.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Omar", UserType.Student);
        await AddBookAsync(campus, "BK-310");
        await AddBookAsync(campus, "BK-311");

        // Still on loan: nothing to settle yet.
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-310", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<decimal>(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-310" }));

        // Returned on time: no fine is due.
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-311", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-311" });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<decimal>(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-311" }));
    }

    [Test]
    public async Task ShouldCapTheOverdueFineAndBlockTheBorrowerUntilTheBookIsBack()
    {
        var school = await SetUpSchoolAsync("Library Fine", "library-fine.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Noor", UserType.Student);
        await AddBookAsync(campus, "BK-200");
        await AddBookAsync(campus, "BK-201");

        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-200", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-200", DateTime.UtcNow.AddDays(-30));

        // 30 late days at 1 a day is capped at 20.
        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-200" });
        fine.ShouldBe(LibraryRules.FineCap);

        // A book past its due date blocks the next loan of the same borrower.
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-201", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-201", DateTime.UtcNow.AddDays(-5));
        await AddBookAsync(campus, "BK-202");
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-202", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student }));
    }

    [Test]
    public async Task ShouldRefuseAStudentsThirdOpenLoanAndAUnavailableCopy()
    {
        var school = await SetUpSchoolAsync("Library Limit", "library-limit.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Ali", UserType.Student);
        foreach (var barcode in new[] { "L-1", "L-2", "L-3" })
        {
            await AddBookAsync(campus, barcode);
        }

        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "L-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "L-2", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "L-3", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student }));

        // A copy already on loan is not available to another borrower.
        var other = await TestApp.PersonAsync(school.Id, "Sara", UserType.Student);
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "L-1", BorrowerId = other, BorrowerType = LibraryBorrowerType.Student }));
    }

    [Test]
    public async Task ShouldRequireTheReasonAndRefuseWritingOffACopyOnLoan()
    {
        var school = await SetUpSchoolAsync("Library Write-off", "library-writeoff.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Hamza", UserType.Student);
        await AddBookAsync(campus, "W-1");
        await AddBookAsync(campus, "W-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "W-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffLibraryCopyCommand { CampusId = campus, Barcode = "W-1", Status = LibraryCopyStatus.Lost, Reason = "Not found" }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffLibraryCopyCommand { CampusId = campus, Barcode = "W-2", Status = LibraryCopyStatus.Damaged, Reason = "  " }));

        await TestApp.SendAsync(new WriteOffLibraryCopyCommand { CampusId = campus, Barcode = "W-2", Status = LibraryCopyStatus.Damaged, Reason = "Water damage on the spine" });
        (await CatalogAsync(campus)).Books.Single(b => b.Title == "Title W-2").AvailableCopies.ShouldBe(0);
    }

    [Test]
    public async Task ShouldKeepTheLibraryDepartmentOpenWhileTheLeavingPersonHasABookOnLoan()
    {
        var school = await SetUpSchoolAsync("Library Exit", "library-exit.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Ali", UserType.Teacher, "Khan");
        await AddBookAsync(campus, "E-1");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "E-1", BorrowerId = teacher, BorrowerType = LibraryBorrowerType.Staff });

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = teacher,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2026, 6, 30),
            Reason = "Resigned to join another school",
        });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library }));

        await TestApp.SendAsync(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "E-1" });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library });
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsCatalogAndRefuseAModuleThatIsOff()
    {
        var one = await SetUpSchoolAsync("Library Isolation One", "library-iso-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        await AddBookAsync(campusOfOne, "I-1");

        var two = await SetUpSchoolAsync("Library Isolation Two", "library-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        (await CatalogAsync(null)).Books.ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new ReturnLibraryLoanCommand { CampusId = campusOfOne, Barcode = "I-1" }));

        var three = await SetUpSchoolAsync("Library Module Off", "library-module-off.localhost", includeLibrary: false);
        var campusOfThree = await TestApp.MainCampusPublicIdAsync(three.Id);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new AddLibraryBookCommand { CampusId = campusOfThree, Title = "T", Author = "A", Category = "C", Barcodes = ["M-1"] }));
    }

    private static async Task AddBookAsync(Guid campus, string barcode) =>
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand
        {
            CampusId = campus,
            Title = "Title " + barcode,
            Author = "Author",
            Category = "Fiction",
            ShelfLocation = "A-1",
            ReplacementCost = 12m,
            Barcodes = [barcode],
        });

    private static async Task<LibraryCatalogDto> CatalogAsync(Guid? campus) =>
        await TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus });

    private static async Task BackdateDueDateAsync(string barcode, DateTime dueAt)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var due = DateOnly.FromDateTime(dueAt);
        var issue = due.AddDays(-LibraryRules.LoanDays);
        await context.LibraryLoans
            .Where(l => l.ReturnDate == null && context.LibraryBookCopies.Any(c => c.Id == l.CopyId && c.Barcode == barcode))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.DueDate, due).SetProperty(l => l.IssueDate, issue));
    }


    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, bool includeLibrary = true)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        var modules = new List<ModuleCode> { ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students };
        if (includeLibrary)
        {
            modules.Add(ModuleCode.Library);
        }

        await TestApp.SubscribeAsync(school.Id, modules.ToArray());
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
