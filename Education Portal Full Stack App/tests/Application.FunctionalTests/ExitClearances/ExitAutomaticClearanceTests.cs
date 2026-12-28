using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;
using EducationPortal.Application.ExitClearances.Commands.RecheckExitClearance;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.ExitClearances.Queries.GetExitClearances;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.DecideEmployeeLoan;
using EducationPortal.Application.HrPayroll.Commands.RequestEmployeeLoan;
using EducationPortal.Application.Inventory.Commands.IssueAssetCustody;
using EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;
using EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;
using EducationPortal.Application.Library.Commands.AddLibraryBook;
using EducationPortal.Application.Library.Commands.IssueLibraryLoan;
using EducationPortal.Application.Library.Commands.ReturnLibraryLoan;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.ExitClearances;

/// <summary>
/// The automatic checks of the exit (EDP-54): the Library, Inventory and Loans departments clear by themselves when the leaving
/// person holds no book, no asset and no open employee loan, and the Library and Inventory recheck clears them once returned.
/// </summary>
public class ExitAutomaticClearanceTests : TestBase
{
    [Test]
    public async Task ShouldClearLibraryAndInventoryAsSoonAsTheExitStartsWhenNothingIsHeld()
    {
        var school = await SetUpSchoolAsync("Auto Clear", "auto-clear.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Sara", UserType.Teacher, "Ahmed");

        await TestApp.SendAsync<Guid>(Start(campus, teacher));

        var exit = (await ListAsync(campus)).Single();
        exit.Library.Cleared.ShouldBeTrue();
        exit.Inventory.Cleared.ShouldBeTrue();
        exit.Loans.Cleared.ShouldBeTrue();
        exit.Status.ShouldBe(ExitClearanceStatus.Cleared);
    }

    [Test]
    public async Task ShouldLeaveLoansOpenWhileALoanIsWaitingForADecision()
    {
        var school = await SetUpSchoolAsync("Auto Loans", "auto-loans.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Hina", UserType.Teacher, "Malik");
        await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Principal = 1000m,
            InstallmentCount = 2,
            StartRecoveryMonth = new DateOnly(2027, 2, 1),
            Reason = "Advance for a family emergency.",
        });

        await TestApp.SendAsync<Guid>(Start(campus, teacher));

        var exit = (await ListAsync(campus)).Single();
        exit.Loans.Cleared.ShouldBeFalse();
        exit.Library.Cleared.ShouldBeTrue();
        exit.Inventory.Cleared.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldLeaveLoansOpenWhileAnApprovedLoanStillHasInstalments()
    {
        var school = await SetUpSchoolAsync("Auto Active Loan", "auto-active-loan.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Rabia", UserType.Teacher, "Noor");
        var loan = await TestApp.SendAsync<Guid>(new RequestEmployeeLoanCommand
        {
            StaffId = teacher,
            CampusId = campus,
            Principal = 1000m,
            InstallmentCount = 2,
            StartRecoveryMonth = new DateOnly(2027, 2, 1),
            Reason = "Advance for a family emergency.",
        });
        await TestApp.RunAsUserAsync(school.Id, "second@auto-active-loan.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync(new DecideEmployeeLoanCommand { LoanId = loan, Approve = true });

        await TestApp.SendAsync<Guid>(Start(campus, teacher));

        (await ListAsync(campus)).Single().Loans.Cleared.ShouldBeFalse();
    }

    [Test]
    public async Task ShouldLeaveLibraryOpenWhileABookIsOnLoanAndClearItOnRecheckOnceReturned()
    {
        var school = await SetUpSchoolAsync("Auto Library", "auto-library.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Ali", UserType.Teacher, "Khan");
        await AddBookAsync(campus, "AUTO-1");
        await TestApp.SendAsync(new IssueLibraryLoanCommand { CampusId = campus, Barcode = "AUTO-1", BorrowerId = teacher, BorrowerType = LibraryBorrowerType.Staff });

        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));
        var open = (await ListAsync(campus)).Single();
        open.Library.Cleared.ShouldBeFalse();
        open.Inventory.Cleared.ShouldBeTrue();

        // Recheck while the book is still out changes nothing.
        await TestApp.SendAsync(new RecheckExitClearanceCommand { ExitId = exit });
        (await ListAsync(campus)).Single().Library.Cleared.ShouldBeFalse();

        await TestApp.SendAsync<decimal>(new ReturnLibraryLoanCommand { CampusId = campus, Barcode = "AUTO-1" });
        await TestApp.SendAsync(new RecheckExitClearanceCommand { ExitId = exit });
        (await ListAsync(campus)).Single().Library.Cleared.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldLeaveInventoryOpenWhileAnAssetIsHeldAndClearItOnRecheckOnceReturned()
    {
        var school = await SetUpSchoolAsync("Auto Inventory", "auto-inventory.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await TestApp.PersonAsync(school.Id, "Noor", UserType.Teacher, "Malik");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "AUTO-LAP-1", Name = "Laptop", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var exit = await TestApp.SendAsync<Guid>(Start(campus, teacher));
        var open = (await ListAsync(campus)).Single();
        open.Inventory.Cleared.ShouldBeFalse();
        open.Library.Cleared.ShouldBeTrue();

        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, ReturnCondition = "Good", NeedsRepair = false });
        await TestApp.SendAsync(new RecheckExitClearanceCommand { ExitId = exit });
        (await ListAsync(campus)).Single().Inventory.Cleared.ShouldBeTrue();
    }

    [Test]
    public async Task ShouldRefuseARecheckOfACompletedExitAndKeepAnotherSchoolsExitOut()
    {
        var one = await SetUpSchoolAsync("Auto Done One", "auto-done-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var teacher = await TestApp.PersonAsync(one.Id, "Hira", UserType.Teacher, "Sheikh");
        var exit = await TestApp.SendAsync<Guid>(Start(campusOfOne, teacher));
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Loans });
        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RecheckExitClearanceCommand { ExitId = exit }));

        var two = await SetUpSchoolAsync("Auto Done Two", "auto-done-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RecheckExitClearanceCommand { ExitId = exit }));
    }

    private static StartExitClearanceCommand Start(Guid campus, Guid staff) =>
        new() { CampusId = campus, StaffId = staff, Type = ExitType.Resignation, ExitDate = new DateOnly(2026, 6, 30), Reason = "Resigned to join another school" };

    private static async Task<IReadOnlyList<ExitClearanceDto>> ListAsync(Guid? campus) =>
        await TestApp.SendAsync<IReadOnlyList<ExitClearanceDto>>(new GetExitClearancesQuery { CampusId = campus });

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

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Library, ModuleCode.Inventory]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }
}
