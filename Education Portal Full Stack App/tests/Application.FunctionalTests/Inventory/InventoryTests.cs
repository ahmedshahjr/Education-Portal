using System.Net;
using EducationPortal.Application.Users.Commands.DeleteUserDetails;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.Inventory.Commands.FinishAssetMaintenance;
using EducationPortal.Application.Inventory.Commands.IssueAssetCustody;
using EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;
using EducationPortal.Application.Inventory.Commands.RetireInventoryUnit;
using EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;
using EducationPortal.Application.Inventory.Queries.GetActiveAssetCustody;
using EducationPortal.Application.Inventory.Queries.GetAssetCustodyHistory;
using EducationPortal.Application.Inventory.Common;
using EducationPortal.Application.Inventory.Queries.GetInventoryUnit;
using EducationPortal.Application.Inventory.Queries.GetInventoryUnits;
using EducationPortal.Application.StaffProfiles.Commands.OnboardStaff;
using EducationPortal.Application.Inventory.Commands.WriteOffIssuedInventoryUnit;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Inventory;

/// <summary>
/// Serialized assets and staff custody (EDP-68): registration, the single-custodian rule, the return inspection and the HR exit gate
/// that stops the Inventory department clearing while a person still holds an asset. Covers the denial cases: another school and
/// a school without the Inventory module.
/// </summary>
public class InventoryTests : TestBase
{
    [Test]
    public async Task ShouldIssueAndReturnAnAssetWithOneCustodianAtATime()
    {
        var school = await SetUpSchoolAsync("Inventory Custody", "inventory-custody.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var other = await StaffAsync(school.Id, "Ali", "Khan");

        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-001", Name = "Laptop", Category = "IT" });

        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good, charger included" });
        var issued = (await ListAsync(campus)).Single();
        issued.Status.ShouldBe(InventoryStatus.Issued);
        issued.HolderId.ShouldBe(teacher);

        // An issued asset cannot be handed to a second person.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = other, IssueCondition = "Good" }));

        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, ReturnCondition = "Screen cracked", NeedsRepair = true });
        var returned = (await ListAsync(campus)).Single();
        returned.Status.ShouldBe(InventoryStatus.Maintenance);
        returned.HolderId.ShouldBeNull();

        // A return of an asset that is not issued is refused.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, NeedsRepair = false }));
    }

    [Test]
    public async Task ShouldRefuseADuplicateSerialNumberOnTheSameCampus()
    {
        var school = await SetUpSchoolAsync("Inventory Serial", "inventory-serial.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "PRJ-9", Name = "Projector", Category = "AV" });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "PRJ-9", Name = "Projector 2", Category = "AV" }));
    }

    [Test]
    public async Task ShouldKeepTheInventoryDepartmentOpenWhileTheLeavingPersonStillHoldsAnAsset()
    {
        var school = await SetUpSchoolAsync("Inventory Exit", "inventory-exit.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Noor", "Ali");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "TAB-4", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = teacher,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2026, 6, 30),
            Reason = "Resigned to join another school",
        });

        // The gate: Inventory cannot clear while the tablet is still with the person.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory }));

        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, NeedsRepair = false });
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory });
    }

    [Test]
    public async Task ShouldNotShowOrChangeAnotherSchoolsAssetAndRefuseAModuleThatIsOff()
    {
        var one = await SetUpSchoolAsync("Inventory Isolation One", "inventory-iso-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfOne, SerialNumber = "CAM-1", Name = "Camera", Category = "Security" });

        // Another school with the module cannot see or change the asset (404).
        var two = await SetUpSchoolAsync("Inventory Isolation Two", "inventory-iso-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = Guid.NewGuid(), IssueCondition = "Good" }));
        (await ListAsync(null)).ShouldBeEmpty();

        // A school whose Inventory module is off is refused (403, MODULE_NOT_ENABLED), before anything else is checked.
        var three = await SetUpSchoolAsync("Inventory Module Off", "inventory-module-off.localhost", includeInventory: false);
        var campusOfThree = await TestApp.MainCampusPublicIdAsync(three.Id);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfThree, SerialNumber = "X-1", Name = "Thing", Category = "Misc" }));
    }

    [Test]
    public async Task ShouldReadOneAssetWithItsHolder()
    {
        var school = await SetUpSchoolAsync("Inventory Single", "inventory-single.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-7", Name = "Laptop", Category = "IT" });
        await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-8", Name = "Other", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var read = await TestApp.SendAsync<InventoryUnitDto>(new GetInventoryUnitQuery { UnitId = unit });

        read.ShouldSatisfyAllConditions(
            u => u.Id.ShouldBe(unit),
            u => u.CampusId.ShouldBe(campus),
            u => u.SerialNumber.ShouldBe("LAP-7"),
            u => u.HolderId.ShouldBe(teacher),
            u => u.HolderName.ShouldBe("Sara Ahmed"));
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<InventoryUnitDto>(new GetInventoryUnitQuery { UnitId = Guid.NewGuid() }));
    }

    [Test]
    public async Task ShouldRefuseToReadAnAssetOfAnotherSchoolOrAnUnassignedCampusOrWithTheModuleOff()
    {
        var mine = await SetUpSchoolAsync("Inventory Read Mine", "inventory-read-mine.localhost");
        var theirs = await SetUpSchoolAsync("Inventory Read Theirs", "inventory-read-theirs.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(theirs.Id);
        TestApp.UseTenant(theirs.Id);
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "CAM-1", Name = "Camera", Category = "AV" });

        await TestApp.RunAsUserAsync(theirs.Id, "clerk@inventory-read-theirs.localhost", TestApp.AdministratorPassword, []);
        TestApp.UseTenant(theirs.Id);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync<InventoryUnitDto>(new GetInventoryUnitQuery { UnitId = unit }));

        await TestApp.RunAsUserAsync(mine.Id, "head@inventory-read-mine.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(mine.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync<InventoryUnitDto>(new GetInventoryUnitQuery { UnitId = unit }));

        var without = await SetUpSchoolAsync("Inventory Read Off", "inventory-read-off.localhost", includeInventory: false);
        TestApp.UseTenant(without.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync<InventoryUnitDto>(new GetInventoryUnitQuery { UnitId = unit }));
    }

    [Test]
    public async Task ShouldListEveryCustodyPeriodNewestFirstWithTheHolderAndTheConditions()
    {
        var school = await SetUpSchoolAsync("Inventory History", "inventory-history.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var other = await StaffAsync(school.Id, "Ali", "Khan");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "CAM-9", Name = "Camera", Category = "Security" });

        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });
        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, ReturnCondition = "Returned in the same state", NeedsRepair = false });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = other, IssueCondition = "Lens cap missing" });

        var history = await TestApp.SendAsync<IReadOnlyList<AssetCustodyPeriodDto>>(new GetAssetCustodyHistoryQuery { UnitId = unit });
        history.Count.ShouldBe(2);
        history[0].HolderName.ShouldBe("Ali Khan");
        history[0].ReturnedOn.ShouldBeNull();
        history[0].IssueCondition.ShouldBe("Lens cap missing");
        history[1].HolderName.ShouldBe("Sara Ahmed");
        history[1].ReturnedOn.ShouldNotBeNull();
        history[1].ReturnCondition.ShouldBe("Returned in the same state");
    }

    [Test]
    public async Task ShouldNotShowAnotherSchoolsCustodyHistory()
    {
        var one = await SetUpSchoolAsync("Inventory History One", "inventory-hist-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var teacher = await StaffAsync(one.Id, "Noor", "Ali");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfOne, SerialNumber = "TAB-7", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var two = await SetUpSchoolAsync("Inventory History Two", "inventory-hist-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new GetAssetCustodyHistoryQuery { UnitId = unit }));
    }

    [Test]
    public async Task ShouldRefuseToDeleteAPersonWhoStillHoldsAnAsset()
    {
        var school = await SetUpSchoolAsync("Inventory Holder", "inventory-holder.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "TAB-1", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new DeleteUserDetailsCommand { Id = teacher }));

        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit });
        await TestApp.SendAsync(new DeleteUserDetailsCommand { Id = teacher });
    }

    [Test]
    public async Task ShouldLetOnlyOneOfTwoSimultaneousIssuesWin()
    {
        var school = await SetUpSchoolAsync("Inventory Race", "inventory-race.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var first = await StaffAsync(school.Id, "Sara", "Ahmed");
        var second = await StaffAsync(school.Id, "Omar", "Khan");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-1", Name = "Laptop", Category = "IT" });

        var attempts = new[] { first, second }
            .Select(holder => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = holder, IssueCondition = "Good" }))
            .ToArray();
        var refused = 0;
        foreach (var attempt in attempts)
        {
            try
            {
                await attempt;
            }
            catch (EducationPortal.Application.Common.Exceptions.ValidationException)
            {
                refused++;
            }
        }

        refused.ShouldBe(1);
    }

    [Test]
    public async Task ShouldFinishMaintenanceAndRetireAnAssetForDisposal()
    {
        var school = await SetUpSchoolAsync("Inventory Disposal", "inventory-disposal.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "PRJ-9", Name = "Projector", Category = "AV" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        // Taken back needing a repair, then repaired and available again.
        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = unit, NeedsRepair = true });
        await TestApp.SendAsync(new FinishAssetMaintenanceCommand { UnitId = unit });
        (await ListAsync(campus)).Single().Status.ShouldBe(InventoryStatus.Available);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = unit, Reason = " " }));

        // Retired for disposal: kept on the register, never issued again.
        await TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = unit, Reason = "Disposed" });
        var disposed = (await ListAsync(campus)).Single();
        disposed.Status.ShouldBe(InventoryStatus.Retired);
        disposed.RetirementReason.ShouldBe("Disposed");
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new FinishAssetMaintenanceCommand { UnitId = unit }));
    }

    [Test]
    public async Task ShouldRefuseToRetireAnIssuedAssetOrFinishMaintenanceOfAnAvailableOne()
    {
        var school = await SetUpSchoolAsync("Inventory Refusals", "inventory-refusals.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Noor", "Ali");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "TAB-2", Name = "Tablet", Category = "IT" });

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new FinishAssetMaintenanceCommand { UnitId = unit }));

        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = unit, Reason = "Disposed" }));
        (await ListAsync(campus)).Single().Status.ShouldBe(InventoryStatus.Issued);
    }

    [Test]
    public async Task ShouldRefuseMaintenanceAndDisposalWhenTheModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Inventory Disposal Off", "inventory-disposal-off.localhost", includeInventory: false);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = Guid.NewGuid(), Reason = "Disposed" }));
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new FinishAssetMaintenanceCommand { UnitId = Guid.NewGuid() }));
        campus.ShouldNotBe(Guid.Empty);
    }

    [Test]
    public async Task ShouldRefuseCustodyChangesOnACampusWhoseInventoryCutoffCoversToday()
    {
        var school = await SetUpSchoolAsync("Inventory Lock", "inventory-lock.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "PRJ-LOCK-1", Name = "Projector", Category = "AV" });

        await TestApp.SendAsync(new SetPeriodCutoffCommand { CampusId = campus, Section = DataLockSection.InventoryCustody, CutoffDate = DateOnly.FromDateTime(DateTime.UtcNow) });

        await Should.ThrowAsync<DataLockViolationException>(() => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" }));
        (await ListAsync(campus)).Single().Status.ShouldBe(InventoryStatus.Available);
    }

    [Test]
    public async Task ShouldWriteOffAnAssetStillHeldSoTheHolderCanBeClearedFromInventory()
    {
        var school = await SetUpSchoolAsync("Inventory Write Off", "inventory-write-off.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Hira", "Khan");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LOST-TAB-1", Name = "Tablet", Category = "IT" });
        var available = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LOST-TAB-2", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = teacher,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2026, 6, 30),
            Reason = "Resigned to join another school",
        });
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory }));

        // The reason is mandatory, and only an asset that is still held can be written off this way.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffIssuedInventoryUnitCommand { UnitId = unit, Reason = "  " }));
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new WriteOffIssuedInventoryUnitCommand { UnitId = available, Reason = "Not held" }));

        await TestApp.SendAsync(new WriteOffIssuedInventoryUnitCommand { UnitId = unit, Reason = "Lost on a school trip" });

        var written = (await ListAsync(campus)).Single(u => u.SerialNumber == "LOST-TAB-1");
        written.Status.ShouldBe(InventoryStatus.Retired);
        await TestApp.SendAsync(new ClearExitDepartmentCommand { ExitId = exit, Department = ExitDepartment.Inventory });

        // The written-off asset cannot be issued again.
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" }));
    }

    [Test]
    public async Task ShouldNotWriteOffAnotherSchoolsAssetAndRefuseAModuleThatIsOff()
    {
        var one = await SetUpSchoolAsync("Inventory Write Off One", "inventory-write-off-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var teacher = await StaffAsync(one.Id, "Omar", "Iqbal");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfOne, SerialNumber = "ISO-TAB-1", Name = "Tablet", Category = "IT" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });

        var two = await SetUpSchoolAsync("Inventory Write Off Two", "inventory-write-off-two.localhost");
        TestApp.UseTenant(two.Id);
        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new WriteOffIssuedInventoryUnitCommand { UnitId = unit, Reason = "Not mine" }));

        var three = await SetUpSchoolAsync("Inventory Write Off Off", "inventory-write-off-off.localhost", includeInventory: false);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new WriteOffIssuedInventoryUnitCommand { UnitId = Guid.NewGuid(), Reason = "Module off" }));
    }

    [Test]
    public async Task ShouldListTheAssetsStaffHoldNowWithTheDaysHeldAndTheHrExitImpact()
    {
        var school = await SetUpSchoolAsync("Inventory Custody List", "inventory-custody-list.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var sara = await StaffAsync(school.Id, "Sara", "Ahmed");
        var ali = await StaffAsync(school.Id, "Ali", "Khan");
        var laptop = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-CL-1", Name = "Laptop", Category = "IT" });
        var camera = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "CAM-CL-1", Name = "Camera", Category = "Security" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = laptop, HolderId = sara, IssueCondition = "Good" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = camera, HolderId = ali, IssueCondition = "Good" });

        // Ali is leaving with the camera still issued: the open exit clearance is blocked by it.
        await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = ali,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2026, 6, 30),
            Reason = "Resigned to join another school",
        });
        await BackdateOpenCustodyAsync(laptop, 5);

        var held = await ListCustodyAsync(campus);
        held.Select(h => h.SerialNumber).ShouldBe(["LAP-CL-1", "CAM-CL-1"]);
        held[0].HolderName.ShouldBe("Sara Ahmed");
        held[0].HolderUserType.ShouldBe(UserType.Teacher);
        held[0].DaysHeld.ShouldBe(5);
        held[0].BlocksHrExit.ShouldBeFalse();

        // Boundary: an asset handed over today has been held for zero days, and blocks the open exit.
        held[1].DaysHeld.ShouldBe(0);
        held[1].BlocksHrExit.ShouldBeTrue();

        // A returned asset drops out of the list.
        await TestApp.SendAsync(new ReturnAssetCustodyCommand { UnitId = laptop, NeedsRepair = false });
        (await ListCustodyAsync(campus)).Select(h => h.SerialNumber).ShouldBe(["CAM-CL-1"]);
    }

    [Test]
    public async Task ShouldShowTheHolderDepartmentFromTheStaffRecordInTheCustodyList()
    {
        var school = await SetUpSchoolAsync("Inventory Custody Department", "inventory-custody-department.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var clerk = await TestApp.PersonAsync(school.Id, "Omar", UserType.Staff, "Farooq");
        var teacher = await StaffAsync(school.Id, "Sara", "Ahmed");
        await TestApp.SendAsync<Guid>(new OnboardStaffCommand
        {
            UserDetailsId = clerk,
            CampusId = campus,
            Track = StaffTrack.NonTeaching,
            ContractType = StaffContractType.Permanent,
            DateOfBirth = new DateOnly(1990, 4, 12),
            JoiningDate = new DateOnly(2020, 8, 1),
            Department = NonTeachingDepartment.Accounts,
            Designation = "Accounts Clerk",
            ShiftRoster = ShiftRoster.Morning,
        });
        var laptop = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "LAP-DEP-1", Name = "Laptop", Category = "IT" });
        var printer = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "PRN-DEP-1", Name = "Printer", Category = "Office" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = laptop, HolderId = clerk, IssueCondition = "Good" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = printer, HolderId = teacher, IssueCondition = "Good" });

        var held = await ListCustodyAsync(campus);

        // The clerk's department comes from the staff record; a teacher with no staff record has none.
        held.Single(h => h.SerialNumber == "LAP-DEP-1").HolderDepartment.ShouldBe(NonTeachingDepartment.Accounts);
        held.Single(h => h.SerialNumber == "PRN-DEP-1").HolderDepartment.ShouldBeNull();
    }

    [Test]
    public async Task ShouldRefuseAnEmptyCampusIdInTheCustodyList()
    {
        var school = await SetUpSchoolAsync("Inventory Custody Empty", "inventory-custody-empty.localhost");
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => ListCustodyAsync(Guid.Empty));
    }

    [Test]
    public async Task ShouldNotListAnotherSchoolsCustodyAndRefuseTheListWhenTheModuleIsOff()
    {
        var one = await SetUpSchoolAsync("Inventory Custody One", "inventory-custody-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var teacher = await StaffAsync(one.Id, "Noor", "Ali");
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfOne, SerialNumber = "PRJ-C1", Name = "Projector", Category = "AV" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = unit, HolderId = teacher, IssueCondition = "Good" });
        (await ListCustodyAsync(null)).Count.ShouldBe(1);

        var two = await SetUpSchoolAsync("Inventory Custody Two", "inventory-custody-two.localhost");
        TestApp.UseTenant(two.Id);
        (await ListCustodyAsync(null)).ShouldBeEmpty();

        var three = await SetUpSchoolAsync("Inventory Custody Off", "inventory-custody-off.localhost", includeInventory: false);
        TestApp.UseTenant(three.Id);
        await Should.ThrowAsync<ModuleNotEnabledException>(() => ListCustodyAsync(null));
    }

    [Test]
    public async Task ShouldRefuseTheCustodyOfACampusTheUserIsNotAssignedTo()
    {
        var school = await SetUpSchoolAsync("Inventory Custody Campus", "inventory-custody-campus.localhost");
        var main = await TestApp.MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdAsync(school.Id, "North");
        TestApp.UseTenant(school.Id);
        var teacher = await StaffAsync(school.Id, "Noor", "Ali");
        var onNorth = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = north, SerialNumber = "PRJ-N1", Name = "Projector", Category = "AV" });
        await TestApp.SendAsync(new IssueAssetCustodyCommand { UnitId = onNorth, HolderId = teacher, IssueCondition = "Good" });

        // A teacher whose role gives the Inventory View right on every campus, but who is assigned to the main campus only.
        var userId = await TestApp.RunAsUserAsync(school.Id, "teacher@inventory-custody-campus.localhost", TestApp.AdministratorPassword, []);
        await GiveInventoryViewOnMainCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => ListCustodyAsync(north));
        (await ListCustodyAsync(main)).ShouldBeEmpty();
        (await ListCustodyAsync(null)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseTheInventoryEndpointsWithoutASignIn()
    {
        var school = await SetUpSchoolAsync("Inventory Anonymous", "inventory-anonymous.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "ANON-1", Name = "Camera", Category = "Security" });

        using var anonymous = TestHttp.CreateDevelopmentSession("inventory-anonymous.localhost");

        (await anonymous.GetAsync("/api/Inventory/custody")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync("/api/Inventory/units")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync($"/api/Inventory/units/{unit}/custody")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ShouldRefuseTheInventoryEndpointsToAUserWithoutTheViewRight()
    {
        var school = await SetUpSchoolAsync("Inventory No Right", "inventory-no-right.localhost");
        await TestApp.RunAsUserAsync(school.Id, "viewless@inventory-no-right.localhost", TestApp.AdministratorPassword, []);
        using var viewless = await SignInOverHttpAsync("inventory-no-right.localhost", "viewless@inventory-no-right.localhost");

        (await viewless.GetAsync("/api/Inventory/custody")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await viewless.GetAsync("/api/Inventory/units")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ShouldRefuseACampusTheUserIsNotAssignedToOverHttp()
    {
        var school = await SetUpSchoolAsync("Inventory Campus Http", "inventory-campus-http.localhost");
        var main = await TestApp.MainCampusPublicIdAsync(school.Id);
        await TestApp.AddAsync(Campus.Create(school.Id, "North", "0002"));
        var north = await CampusPublicIdAsync(school.Id, "North");
        TestApp.UseTenant(school.Id);
        var userId = await TestApp.RunAsUserAsync(school.Id, "viewer@inventory-campus-http.localhost", TestApp.AdministratorPassword, []);
        await GiveInventoryViewOnMainCampusAsync(school.Id, userId);
        using var viewer = await SignInOverHttpAsync("inventory-campus-http.localhost", "viewer@inventory-campus-http.localhost");

        (await viewer.GetAsync($"/api/Inventory/custody?campusId={north}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await viewer.GetAsync($"/api/Inventory/units?campusId={north}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // The campus the user is assigned to is still readable (the positive control for the refusals above).
        (await viewer.GetAsync($"/api/Inventory/custody?campusId={main}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task ShouldReturnNotFoundForAnotherSchoolsAssetOverHttp()
    {
        var one = await SetUpSchoolAsync("Inventory Http One", "inventory-http-one.localhost");
        var campusOfOne = await TestApp.MainCampusPublicIdAsync(one.Id);
        TestApp.UseTenant(one.Id);
        var unit = await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campusOfOne, SerialNumber = "HTTP-ISO-1", Name = "Camera", Category = "Security" });

        await SetUpSchoolAsync("Inventory Http Two", "inventory-http-two.localhost");
        using var adminTwo = await SignInOverHttpAsync("inventory-http-two.localhost", "admin@inventory-http-two.localhost");

        (await adminTwo.GetAsync($"/api/Inventory/units/{unit}/custody")).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var custody = await adminTwo.GetAsync("/api/Inventory/custody");
        custody.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await custody.Content.ReadAsStringAsync()).ShouldBe("[]");
    }

    [Test]
    public async Task ShouldRefuseTheInventoryEndpointsWithModuleNotEnabledOverHttp()
    {
        await SetUpSchoolAsync("Inventory Http Off", "inventory-http-off.localhost", includeInventory: false);
        using var admin = await SignInOverHttpAsync("inventory-http-off.localhost", "admin@inventory-http-off.localhost");

        using var custody = await admin.GetAsync("/api/Inventory/custody");
        custody.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await custody.Content.ReadAsStringAsync()).ShouldContain(ModuleNotEnabledException.ErrorCode);

        using var units = await admin.GetAsync("/api/Inventory/units");
        units.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await units.Content.ReadAsStringAsync()).ShouldContain(ModuleNotEnabledException.ErrorCode);
    }

    /// <summary>Signs in over HTTP on the school's domain, as the Angular client does. The caller disposes the session.</summary>
    private static async Task<HttpSession> SignInOverHttpAsync(string domain, string email)
    {
        var session = TestHttp.CreateDevelopmentSession(domain);
        using var response = await session.SignInAsync(email, TestApp.AdministratorPassword);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }

    private static async Task<IReadOnlyList<InventoryUnitDto>> ListAsync(Guid? campus) =>
        await TestApp.SendAsync<IReadOnlyList<InventoryUnitDto>>(new GetInventoryUnitsQuery { CampusId = campus });

    private static async Task<Guid> StaffAsync(int schoolId, string firstName, string lastName) =>
        await TestApp.PersonAsync(schoolId, firstName, UserType.Teacher, lastName);


    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain, bool includeInventory = true)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        var modules = new List<ModuleCode> { ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students };
        if (includeInventory)
        {
            modules.Add(ModuleCode.Inventory);
        }

        await TestApp.SubscribeAsync(school.Id, modules.ToArray());
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    [Test]
    public async Task ShouldStoreThePurchaseCostAndDatesAndShowThemInTheRegister()
    {
        var school = await SetUpSchoolAsync("Inventory Purchase", "inventory-purchase.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand
        {
            CampusId = campus,
            SerialNumber = "LAP-PUR-1",
            Name = "Laptop",
            Category = "IT",
            PurchaseCost = 1250.50m,
            PurchasedOn = new DateOnly(2026, 3, 1),
            WarrantyExpiresOn = new DateOnly(2029, 3, 1),
        });

        var unit = (await ListAsync(campus)).Single();
        unit.PurchaseCost.ShouldBe(1250.50m);
        unit.PurchasedOn.ShouldBe(new DateOnly(2026, 3, 1));
        unit.WarrantyExpiresOn.ShouldBe(new DateOnly(2029, 3, 1));
    }

    [Test]
    public async Task ShouldRefuseANegativeCostOrAWarrantyThatEndsBeforeThePurchase()
    {
        var school = await SetUpSchoolAsync("Inventory Warranty", "inventory-warranty.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand
        {
            CampusId = campus, SerialNumber = "PRJ-NEG", Name = "Projector", Category = "AV", PurchaseCost = -1m,
        }));

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand
        {
            CampusId = campus,
            SerialNumber = "PRJ-WAR",
            Name = "Projector",
            Category = "AV",
            PurchasedOn = new DateOnly(2026, 3, 1),
            WarrantyExpiresOn = new DateOnly(2026, 2, 28),
        }));

        (await ListAsync(campus)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldAcceptThePurchaseCostLimitAndRefuseOneCentMore()
    {
        var school = await SetUpSchoolAsync("Inventory Limit", "inventory-limit.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand { CampusId = campus, SerialNumber = "EXP-MAX", Name = "Server", Category = "IT", PurchaseCost = InventoryUnit.PurchaseCostMax });
        (await ListAsync(campus)).Single().PurchaseCost.ShouldBe(InventoryUnit.PurchaseCostMax);

        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync<Guid>(new RegisterInventoryUnitCommand
        {
            CampusId = campus, SerialNumber = "EXP-OVER", Name = "Server", Category = "IT", PurchaseCost = InventoryUnit.PurchaseCostMax + 0.01m,
        }));
    }

    private static async Task<IReadOnlyList<ActiveAssetCustodyDto>> ListCustodyAsync(Guid? campus) =>
        await TestApp.SendAsync<IReadOnlyList<ActiveAssetCustodyDto>>(new GetActiveAssetCustodyQuery { CampusId = campus });

    /// <summary>Moves the hand-over date of the open custody of an asset back, so the days held can be checked.</summary>
    private static async Task BackdateOpenCustodyAsync(Guid unit, int days)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var unitId = await context.InventoryUnits.Where(u => u.PublicId == unit).Select(u => u.Id).SingleAsync();
        var issuedOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days);
        await context.AssetCustodyLogs
            .Where(l => l.InventoryUnitId == unitId && l.ReturnedOn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.IssuedOn, issuedOn));
    }

    private static async Task<Guid> CampusPublicIdAsync(int schoolId, string name)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Name == name).Select(c => c.PublicId).SingleAsync();
    }

    /// <summary>Gives the user the Inventory View right on every campus, and assigns the user's person to the main campus only.</summary>
    private static async Task GiveInventoryViewOnMainCampusAsync(int schoolId, string userId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var role = SchoolRole.Create(schoolId, "Inventory viewer");
        context.SchoolRoles.Add(role);
        await context.SaveChangesAsync();

        var module = await context.Modules.SingleAsync(m => m.Code == ModuleCode.Inventory);
        var campus = await context.Campuses.SingleAsync(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main);
        context.RolePermissions.Add(RolePermission.Create(role, module, campus, allCampuses: true, true, false, false, false, false, false, false));
        context.AccountRoles.Add(AccountRole.Create(schoolId, userId, role.Id));

        var person = UserDetails.Create(schoolId, "Inventory", null, "Viewer", UserType.Teacher, null);
        context.UserDetails.Add(person);
        await context.SaveChangesAsync();
        context.UserCampuses.Add(UserCampus.Create(schoolId, person.Id, campus.Id));

        var user = await userManager.FindByIdAsync(userId) ?? throw new InvalidOperationException("The account is missing.");
        user.UserDetailsId = person.Id;
        await userManager.UpdateAsync(user);
        await context.SaveChangesAsync();
    }
}
