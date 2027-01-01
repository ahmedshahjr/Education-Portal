using EducationPortal.Application.AcademicCalendar.Commands.CreateAcademicYear;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.Library.Commands.AddLibraryBook;
using EducationPortal.Application.Library.Commands.IssueLibraryLoan;
using EducationPortal.Application.Library.Commands.RemoveLibraryBook;
using EducationPortal.Application.Library.Commands.RemoveLibraryCopy;
using EducationPortal.Application.Library.Commands.ReturnLibraryLoan;
using EducationPortal.Application.Library.Commands.SettleLibraryFine;
using EducationPortal.Application.Library.Commands.UpdateLibrarySettings;
using EducationPortal.Application.Library.Queries.GetLibrarySettings;
using EducationPortal.Application.Library.Commands.WriteOffLibraryCopy;
using EducationPortal.Application.Library.Commands.WriteOffLibraryLoan;
using EducationPortal.Application.Library.Queries.GetLibraryBook;
using EducationPortal.Application.Library.Queries.GetLibraryBorrowers;
using EducationPortal.Application.Library.Queries.GetLibraryCatalog;
using EducationPortal.Application.Library.Queries.GetMyLibraryLoans;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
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
    public async Task ShouldReportNoCurrencyForASchoolWithoutACountryAndKeepTheCatalogWorking()
    {
        var school = await SetUpSchoolAsync("Library Currency", "library-currency.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        var catalog = await CatalogAsync(campus);

        catalog.CurrencyCode.ShouldBeNull();
        catalog.CurrencyDecimals.ShouldBe(2);
    }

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
    public async Task ShouldListStudentsAndStaffAsBorrowersSeparatelyAndOnlyForThisSchool()
    {
        var other = await SetUpSchoolAsync("Library Borrowers Other", "library-borrowers-other.localhost");
        TestApp.UseTenant(other.Id);
        await TestApp.PersonAsync(other.Id, "Elsewhere", UserType.Student);

        var school = await SetUpSchoolAsync("Library Borrowers", "library-borrowers.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Zain", UserType.Student);
        var teacher = await TestApp.PersonAsync(school.Id, "Ali", UserType.Teacher);

        var students = await TestApp.SendAsync<IReadOnlyList<LibraryBorrowerDto>>(new GetLibraryBorrowersQuery { CampusId = campus, BorrowerType = LibraryBorrowerType.Student });
        students.Select(b => b.Id).ShouldBe([student]);
        var staff = await TestApp.SendAsync<IReadOnlyList<LibraryBorrowerDto>>(new GetLibraryBorrowersQuery { CampusId = campus, BorrowerType = LibraryBorrowerType.Staff });
        staff.Select(b => b.Id).ShouldBe([teacher]);

        var off = await SetUpSchoolAsync("Library Borrowers Off", "library-borrowers-off.localhost", includeLibrary: false);
        var campusOfOff = await TestApp.MainCampusPublicIdAsync(off.Id);
        TestApp.UseTenant(off.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<LibraryBorrowerDto>>(new GetLibraryBorrowersQuery { CampusId = campusOfOff, BorrowerType = LibraryBorrowerType.Student }));
    }

    [Test]
    public async Task ShouldRemoveOnlyWhatWasNeverLentAndOnlyInThisSchool()
    {
        var school = await SetUpSchoolAsync("Library Remove", "library-remove.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Zain", UserType.Student);
        await AddBookAsync(campus, "RM-1");
        await AddBookAsync(campus, "RM-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "RM-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        var books = (await CatalogAsync(campus)).Books;
        var lent = books.Single(b => b.Title == "Title RM-1").Id;
        var unlent = books.Single(b => b.Title == "Title RM-2").Id;

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RemoveLibraryBookCommand { BookId = lent }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RemoveLibraryCopyCommand { CampusId = campus, Barcode = "RM-1" }));

        var other = await SetUpSchoolAsync("Library Remove Other", "library-remove-other.localhost");
        TestApp.UseTenant(other.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RemoveLibraryBookCommand { BookId = unlent }));

        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new RemoveLibraryCopyCommand { CampusId = campus, Barcode = "RM-2" });
        await TestApp.SendAsync(new RemoveLibraryBookCommand { BookId = unlent });
        (await CatalogAsync(campus)).Books.Single().Id.ShouldBe(lent);
    }

    [Test]
    public async Task ShouldListNoBorrowedBooksForAnAccountWithoutAPersonAndRefuseWhileTheModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Library Mine", "library-mine.localhost");
        TestApp.UseTenant(school.Id);
        (await TestApp.SendAsync<IReadOnlyList<MyLibraryLoanDto>>(new GetMyLibraryLoansQuery())).ShouldBeEmpty();

        var off = await SetUpSchoolAsync("Library Mine Off", "library-mine-off.localhost", includeLibrary: false);
        TestApp.UseTenant(off.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<IReadOnlyList<MyLibraryLoanDto>>(new GetMyLibraryLoansQuery()));
    }

    [Test]
    public async Task ShouldApplyTheSchoolsOwnLoanRulesAndKeepThemToItself()
    {
        var one = await SetUpSchoolAsync("Library Rules One", "library-rules-one.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var student = await TestApp.PersonAsync(one.Id, "Yusuf", UserType.Student);

        // Until the school changes them, the defaults apply.
        var defaults = await TestApp.SendAsync<LibrarySettingsDto>(new GetLibrarySettingsQuery());
        defaults.ShouldBe(new LibrarySettingsDto(LibraryRules.MaxStudentLoans, LibraryRules.MaxStaffLoans, LibraryRules.LoanDays, LibraryRules.DailyFine, LibraryRules.FineCap));

        await TestApp.SendAsync(new UpdateLibrarySettingsCommand { MaxStudentLoans = 1, MaxStaffLoans = 5, LoanDays = 7, DailyFine = 2m, FineCap = 10m });
        (await TestApp.SendAsync<LibrarySettingsDto>(new GetLibrarySettingsQuery())).MaxStudentLoans.ShouldBe(1);

        // One loan is the school's limit for a student.
        await AddBookAsync(campus, "BK-400");
        await AddBookAsync(campus, "BK-401");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-400", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-401", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student }));

        // Three days late at 2 a day is 6, under the school's cap of 10.
        await BackdateDueDateAsync("BK-400", DateTime.UtcNow.AddDays(-3));
        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-400" });
        fine.ShouldBe(6m);

        // Another school keeps the defaults.
        var two = await SetUpSchoolAsync("Library Rules Two", "library-rules-two.localhost");
        TestApp.UseTenant(two.Id);
        (await TestApp.SendAsync<LibrarySettingsDto>(new GetLibrarySettingsQuery())).MaxStudentLoans.ShouldBe(LibraryRules.MaxStudentLoans);
    }

    [Test]
    public async Task ShouldRefuseInvalidLibraryRulesAndAModuleThatIsOff()
    {
        var school = await SetUpSchoolAsync("Library Rules Invalid", "library-rules-invalid.localhost");
        TestApp.UseTenant(school.Id);

        // A negative fine and a zero loan period are refused.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new UpdateLibrarySettingsCommand { MaxStudentLoans = 2, MaxStaffLoans = 5, LoanDays = 14, DailyFine = -1m, FineCap = 20m }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new UpdateLibrarySettingsCommand { MaxStudentLoans = 2, MaxStaffLoans = 5, LoanDays = 0, DailyFine = 1m, FineCap = 20m }));

        // A school without the Library module is refused.
        var off = await SetUpSchoolAsync("Library Rules Off", "library-rules-off.localhost", includeLibrary: false);
        TestApp.UseTenant(off.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new UpdateLibrarySettingsCommand { MaxStudentLoans = 2, MaxStaffLoans = 5, LoanDays = 14, DailyFine = 1m, FineCap = 20m }));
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

    [Test]
    public async Task ShouldRefuseLendingAndReturningOnACampusWhoseLibraryCutoffCoversToday()
    {
        var school = await SetUpSchoolAsync("Library Lock", "library-lock.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Zain", UserType.Student);
        await AddBookAsync(campus, "BK-LOCK-1");
        await AddBookAsync(campus, "BK-LOCK-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-LOCK-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });

        // The Library circulation section is closed through today (EDP-6).
        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.LibraryCirculation, CutoffDate = DateOnly.FromDateTime(DateTime.UtcNow) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-LOCK-2", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student }));
        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-LOCK-1" }));
        (await CatalogAsync(campus)).OpenLoans.Single().Barcode.ShouldBe("BK-LOCK-1");
    }

    [Test]
    public async Task ShouldPostAStudentsFineToTheFeesLedgerWhenFeesIsOn()
    {
        var school = await TestApp.AddSchoolAsync("Library Fees On", "library-fees-on.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Library, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, "admin@library-fees-on.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Zain", UserType.Student);
        await TestApp.SendAsync(new CreateAcademicYearCommand { Name = "2026-27", StartDate = new DateOnly(2026, 4, 1), EndDate = new DateOnly(2027, 3, 31), IsCurrent = true });
        await AddBookAsync(campus, "BK-FEE-1");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-FEE-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-FEE-1", DateTime.UtcNow.AddDays(-3));

        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-FEE-1" });

        fine.ShouldBeGreaterThan(0m);
        (await FeeInvoiceNetsAsync(school.Id)).ShouldBe([fine]);

        // The fine is paid through the fees, so the counter does not take it again.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-FEE-1" }));
    }

    [Test]
    public async Task ShouldPostAFineToFeesWhenTheAcademicYearNameIsLongerThanANineCharacterYear()
    {
        // Academic year names go up to 20 characters; the fee invoice must store the same name or posting fails.
        var school = await TestApp.AddSchoolAsync("Library Long Year", "library-long-year.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Library, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, "admin@library-long-year.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Hira", UserType.Student);
        await TestApp.SendAsync(new CreateAcademicYearCommand { Name = "2026-2027 Academic", StartDate = new DateOnly(2026, 4, 1), EndDate = new DateOnly(2027, 3, 31), IsCurrent = true });
        await AddBookAsync(campus, "BK-LONG-1");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-LONG-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-LONG-1", DateTime.UtcNow.AddDays(-3));

        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-LONG-1" });

        fine.ShouldBeGreaterThan(0m);
        (await FeeInvoiceNetsAsync(school.Id)).ShouldBe([fine]);
    }

    [Test]
    public async Task ShouldKeepAFineAtTheCounterWhenFeesIsOffOrTheBorrowerIsStaff()
    {
        var school = await SetUpSchoolAsync("Library Fees Off", "library-fees-off.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Yusuf", UserType.Student);
        await TestApp.SendAsync(new CreateAcademicYearCommand { Name = "2026-27", StartDate = new DateOnly(2026, 4, 1), EndDate = new DateOnly(2027, 3, 31), IsCurrent = true });
        await AddBookAsync(campus, "BK-FEE-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "BK-FEE-2", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("BK-FEE-2", DateTime.UtcNow.AddDays(-3));

        var fine = await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "BK-FEE-2" });

        fine.ShouldBeGreaterThan(0m);
        (await FeeInvoiceNetsAsync(school.Id)).ShouldBeEmpty();
        (await TestApp.SendAsync<decimal>(new SettleLibraryFineCommand { CampusId = campus, Barcode = "BK-FEE-2" })).ShouldBe(fine);
    }

    [Test]
    public async Task ShouldCloseALostLoanAtTheReplacementCostSoTheExitCanClearLibrary()
    {
        var school = await SetUpSchoolAsync("Library Lost Loan", "library-lost-loan.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Sana", UserType.Teacher, "Malik");
        await AddBookAsync(campus, "LOST-1");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "LOST-1", BorrowerId = teacher, BorrowerType = LibraryBorrowerType.Staff });

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = teacher,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2026, 6, 30),
            Reason = "Resigned to join another school",
        });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library }));

        // A copy that is not on loan cannot be closed as lost, and the reason is mandatory.
        await AddBookAsync(campus, "LOST-2");
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffLibraryLoanCommand { CampusId = campus, Barcode = "LOST-2", Reason = "Not found" }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffLibraryLoanCommand { CampusId = campus, Barcode = "LOST-1", Reason = "  " }));

        var charge = await TestApp.SendAsync<decimal>(new WriteOffLibraryLoanCommand { CampusId = campus, Barcode = "LOST-1", Reason = "Borrower reports it lost" });

        charge.ShouldBe(12m);
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Library });
        (await CatalogAsync(campus)).Books.Single(b => b.Title == "Title LOST-1").AvailableCopies.ShouldBe(0);
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "LOST-1" }));
    }

    [Test]
    public async Task ShouldPostTheReplacementChargeOfAStudentsLostBookToFeesWhenFeesIsOn()
    {
        var school = await TestApp.AddSchoolAsync("Library Lost Fees", "library-lost-fees.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Library, ModuleCode.Fees]);
        await TestApp.RunAsUserAsync(school.Id, "admin@library-lost-fees.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Noor", UserType.Student);
        await TestApp.SendAsync(new CreateAcademicYearCommand { Name = "2026-27", StartDate = new DateOnly(2026, 4, 1), EndDate = new DateOnly(2027, 3, 31), IsCurrent = true });
        await AddBookAsync(campus, "LOST-FEE");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "LOST-FEE", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });

        var charge = await TestApp.SendAsync<decimal>(new WriteOffLibraryLoanCommand { CampusId = campus, Barcode = "LOST-FEE", Reason = "Lost on a trip" });

        (await FeeInvoiceNetsAsync(school.Id)).ShouldBe([charge]);
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new SettleLibraryFineCommand { CampusId = campus, Barcode = "LOST-FEE" }));
    }

    [Test]
    public async Task ShouldRefuseClosingALostLoanOfAnotherSchoolOrWhenTheModuleIsOff()
    {
        var one = await SetUpSchoolAsync("Library Lost Iso One", "library-lost-iso-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var student = await TestApp.PersonAsync(one.Id, "Bilal", UserType.Student);
        await AddBookAsync(campusOfOne, "ISO-LOST");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campusOfOne, Barcode = "ISO-LOST", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });

        var two = await SetUpSchoolAsync("Library Lost Iso Two", "library-lost-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new WriteOffLibraryLoanCommand { CampusId = campusOfOne, Barcode = "ISO-LOST", Reason = "Not mine" }));

        var three = await SetUpSchoolAsync("Library Lost Module Off", "library-lost-module-off.localhost", includeLibrary: false);
        var campusOfThree = await TestApp.MainCampusPublicIdAsync(three.Id);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new WriteOffLibraryLoanCommand { CampusId = campusOfThree, Barcode = "ISO-LOST", Reason = "Module off" }));
    }

    [Test]
    public async Task ShouldFilterTheCatalogBySearchCategoryCopyStatusAndOverdueLoans()
    {
        var school = await SetUpSchoolAsync("Library Filters", "library-filters.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var dana = await TestApp.PersonAsync(school.Id, "Dana", UserType.Student, "Rahman");
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand { CampusId = campus, Isbn = "978-1", Title = "Atlas", Author = "Author", Category = "Science", ReplacementCost = 30m, Barcodes = ["ATL-1", "ATL-2"] });
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand { CampusId = campus, Title = "Poems", Author = "Author", Category = "Fiction", ReplacementCost = 10m, Barcodes = ["POE-1"] });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "ATL-1", BorrowerId = dana, BorrowerType = LibraryBorrowerType.Student });

        async Task<LibraryCatalogDto> Filtered(string? search = null, string? category = null, LibraryCopyStatus? status = null, bool overdue = false) =>
            await TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus, Search = search, Category = category, CopyStatus = status, OverdueOnly = overdue });

        // Search by title, ISBN, copy barcode, and the name of a borrower with an open loan (case-insensitive, trimmed).
        (await Filtered(search: "  ATLAS ")).Books.Select(b => b.Title).ShouldBe(["Atlas"]);
        (await Filtered(search: "978-1")).Books.Select(b => b.Title).ShouldBe(["Atlas"]);
        (await Filtered(search: "poe-1")).Books.Select(b => b.Title).ShouldBe(["Poems"]);
        var byBorrower = await Filtered(search: "dana rahman");
        byBorrower.Books.Select(b => b.Title).ShouldBe(["Atlas"]);
        byBorrower.OpenLoans.Select(l => l.Barcode).ShouldBe(["ATL-1"]);

        // A LIKE wildcard is a plain character, not a pattern.
        (await Filtered(search: "%")).Books.ShouldBeEmpty();
        (await Filtered(search: "   ")).Books.Count.ShouldBe(2);

        // Category filters titles and loans; the category list is not filtered.
        var science = await Filtered(category: "Science");
        science.Books.Select(b => b.Title).ShouldBe(["Atlas"]);
        science.OpenLoans.Select(l => l.Barcode).ShouldBe(["ATL-1"]);
        (await Filtered(category: "Fiction")).OpenLoans.ShouldBeEmpty();
        science.Categories.ShouldBe(["Fiction", "Science"]);

        // Copy status: titles with a copy in that status; loans only for Issued.
        (await Filtered(status: LibraryCopyStatus.Lost)).Books.ShouldBeEmpty();
        (await Filtered(status: LibraryCopyStatus.Available)).Books.Count.ShouldBe(2);
        var issued = await Filtered(status: LibraryCopyStatus.Issued);
        issued.Books.Select(b => b.Title).ShouldBe(["Atlas"]);
        issued.OpenLoans.Count.ShouldBe(1);
        (await Filtered(status: LibraryCopyStatus.Damaged)).OpenLoans.ShouldBeEmpty();

        // Overdue only: nothing is late yet; after backdating the due date the loan appears.
        (await Filtered(overdue: true)).OpenLoans.ShouldBeEmpty();
        await BackdateDueDateAsync("ATL-1", DateTime.UtcNow.AddDays(-2));
        var overdue = await Filtered(overdue: true);
        overdue.OpenLoans.Select(l => l.Barcode).ShouldBe(["ATL-1"]);
        overdue.OpenLoans.Single().OverdueDays.ShouldBe(2);
        overdue.Books.Count.ShouldBe(2);
    }

    [Test]
    public async Task ShouldRefuseSearchAndCategoryTextLongerThanTheLimit()
    {
        var school = await SetUpSchoolAsync("Library Filter Limits", "library-filter-limits.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        // The search limit is 100 characters and the category limit 50: the limit itself is allowed.
        await TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus, Search = new string('s', 100), Category = new string('c', 50) });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus, Search = new string('s', 101) }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus, Category = new string('c', 51) }));
    }

    [Test]
    public async Task ShouldShowACopysHolderAndTheCirculationHistoryOfATitle()
    {
        var school = await SetUpSchoolAsync("Library Detail", "library-detail.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var dana = await TestApp.PersonAsync(school.Id, "Dana", UserType.Student, "Rahman");
        var omar = await TestApp.PersonAsync(school.Id, "Omar", UserType.Teacher, "Haddad");
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand { CampusId = campus, Title = "Atlas", Author = "Author", Category = "Science", ReplacementCost = 30m, Barcodes = ["DET-1", "DET-2"] });
        var bookId = (await CatalogAsync(campus)).Books.Single().Id;

        // DET-1 goes out and comes back, then goes out again to a staff member.
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "DET-1", BorrowerId = dana, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "DET-1" });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "DET-1", BorrowerId = omar, BorrowerType = LibraryBorrowerType.Staff });

        var detail = await TestApp.SendAsync<LibraryBookDetailDto>(new GetLibraryBookQuery { BookId = bookId });

        detail.Title.ShouldBe("Atlas");
        detail.ReplacementCost.ShouldBe(30m);
        detail.CampusId.ShouldBe(campus);
        var issued = detail.Copies.Single(c => c.Barcode == "DET-1");
        issued.Status.ShouldBe(LibraryCopyStatus.Issued);
        issued.HolderName.ShouldBe("Omar Haddad");
        issued.HolderType.ShouldBe(LibraryBorrowerType.Staff);
        issued.DueDate.ShouldNotBeNull();
        var shelved = detail.Copies.Single(c => c.Barcode == "DET-2");
        shelved.Status.ShouldBe(LibraryCopyStatus.Available);
        shelved.HolderName.ShouldBeNull();

        // The history keeps the returned loan too, newest first, and is not truncated.
        detail.History.Count.ShouldBe(2);
        detail.History[0].ReturnDate.ShouldBeNull();
        detail.History[0].BorrowerName.ShouldBe("Omar Haddad");
        detail.History[1].ReturnDate.ShouldNotBeNull();
        detail.History[1].BorrowerName.ShouldBe("Dana Rahman");
        detail.HistoryTruncated.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldMarkAnOpenLoanIssuedOrOverdueOnTheCatalogue()
    {
        var school = await SetUpSchoolAsync("Library Status", "library-status.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var dana = await TestApp.PersonAsync(school.Id, "Dana", UserType.Student, "Rahman");
        await AddBookAsync(campus, "STA-1");
        await AddBookAsync(campus, "STA-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "STA-1", BorrowerId = dana, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "STA-2", BorrowerId = dana, BorrowerType = LibraryBorrowerType.Student });
        await BackdateDueDateAsync("STA-2", DateTime.UtcNow.AddDays(-2));

        // A loan within its period is Issued; one past its due date is Overdue.
        var catalog = await CatalogAsync(campus);
        catalog.OpenLoans.Single(l => l.Barcode == "STA-1").Status.ShouldBe(LibraryLoanStatus.Issued);
        catalog.OpenLoans.Single(l => l.Barcode == "STA-2").Status.ShouldBe(LibraryLoanStatus.Overdue);
    }

    [Test]
    public async Task ShouldDenyATitleOfAnotherSchoolAndADetailWhenTheModuleIsOff()
    {
        var one = await SetUpSchoolAsync("Library Detail Iso One", "library-detail-iso-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        await TestApp.SendAsync<Guid>(new AddLibraryBookCommand { CampusId = campusOfOne, Title = "Private", Author = "A", Category = "C", Barcodes = ["PRV-1"] });
        var bookOfOne = (await CatalogAsync(campusOfOne)).Books.Single().Id;

        var two = await SetUpSchoolAsync("Library Detail Iso Two", "library-detail-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetLibraryBookQuery { BookId = bookOfOne }));

        var three = await SetUpSchoolAsync("Library Detail Off", "library-detail-off.localhost", includeLibrary: false);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new GetLibraryBookQuery { BookId = bookOfOne }));
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedToAndHideItsTitles()
    {
        var school = await SetUpSchoolAsync("Library Campus Denial", "library-campus-denial.localhost");
        var main = await TestApp.MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdAsync(school.Id, "North");
        TestApp.UseTenant(school.Id);
        await AddBookAsync(main, "CD-MAIN");
        await AddBookAsync(north, "CD-NORTH");
        var northTitle = (await CatalogAsync(north)).Books.Single().Id;

        // A librarian whose role gives the Library View right on every campus, but who is assigned to the main campus only.
        var userId = await TestApp.RunAsUserAsync(school.Id, "librarian@library-campus-denial.localhost", TestApp.AdministratorPassword, []);
        await GiveLibraryViewOnMainCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        (await CatalogAsync(null)).Books.Select(b => b.Title).ShouldBe(["Title CD-MAIN"]);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = north }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<LibraryBookDetailDto>(new GetLibraryBookQuery { BookId = northTitle }));
    }

    [Test]
    public async Task ShouldRefuseTheCatalogAndTheTitleToAUserWithoutTheLibraryRight()
    {
        var school = await SetUpSchoolAsync("Library No Right", "library-no-right.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        await AddBookAsync(campus, "NR-1");
        var title = (await CatalogAsync(campus)).Books.Single().Id;

        // A signed-in account with no role holds no Library right.
        await TestApp.RunAsUserAsync(school.Id, "clerk@library-no-right.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus }));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery()));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<LibraryBookDetailDto>(new GetLibraryBookQuery { BookId = title }));
    }

    [Test]
    public async Task ShouldHideAnotherSchoolsCampusAndTitlesFromTheCatalogAndTheTitleDetail()
    {
        var one = await SetUpSchoolAsync("Library Hide One", "library-hide-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        await AddBookAsync(campusOfOne, "HIDE-1");
        var titleOfOne = (await CatalogAsync(campusOfOne)).Books.Single().Id;

        var two = await SetUpSchoolAsync("Library Hide Two", "library-hide-two.localhost");
        TestApp.UseTenant(two.Id);
        (await CatalogAsync(null)).Books.ShouldBeEmpty();
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campusOfOne }));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<LibraryBookDetailDto>(new GetLibraryBookQuery { BookId = titleOfOne }));
    }

    [Test]
    public async Task ShouldRefuseTheCatalogAndTheTitleWhenTheLibraryModuleIsOff()
    {
        var off = await SetUpSchoolAsync("Library Catalog Off", "library-catalog-off.localhost", includeLibrary: false);
        var campus = await TestApp.MainCampusPublicIdAsync(off.Id);
        TestApp.UseTenant(off.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery { CampusId = campus }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<LibraryCatalogDto>(new GetLibraryCatalogQuery()));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<LibraryBookDetailDto>(new GetLibraryBookQuery { BookId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldStoreTheDayALostLoanWasReportedAndLeaveItEmptyOtherwise()
    {
        var school = await SetUpSchoolAsync("Library Lost Date", "library-lost-date.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var student = await TestApp.PersonAsync(school.Id, "Maryam", UserType.Student);
        await AddBookAsync(campus, "LSD-1");
        await AddBookAsync(campus, "LSD-2");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "LSD-1", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "LSD-2", BorrowerId = student, BorrowerType = LibraryBorrowerType.Student });
        await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "LSD-2" });

        await TestApp.SendAsync<decimal>(new WriteOffLibraryLoanCommand { CampusId = campus, Barcode = "LSD-1", Reason = "Lost on a bus" });

        // The lost loan keeps the day it was reported; a loan returned normally has no lost day.
        (await LostOnAsync(school.Id, "LSD-1")).ShouldBe([(DateOnly?)DateOnly.FromDateTime(DateTime.UtcNow)]);
        (await LostOnAsync(school.Id, "LSD-2")).ShouldBe([(DateOnly?)null]);
    }

    private static async Task<List<DateOnly?>> LostOnAsync(int schoolId, string barcode)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.LibraryLoans
            .Where(l => l.SchoolId == schoolId && context.LibraryBookCopies.Any(c => c.Id == l.CopyId && c.Barcode == barcode))
            .OrderBy(l => l.Id)
            .Select(l => l.LostOn)
            .ToListAsync();
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Gives the account a role with the Library View right on every campus, makes it a person of the school and assigns the main campus only.</summary>
    private static async Task GiveLibraryViewOnMainCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Library viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Library);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Library", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }

    private static async Task<List<decimal>> FeeInvoiceNetsAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.FeeInvoices.Where(i => i.SchoolId == schoolId).Select(i => i.Net).ToListAsync();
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
