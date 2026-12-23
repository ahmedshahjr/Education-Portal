using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.DataLocks.Commands.SetPeriodCutoff;
using EducationPortal.Application.ExitClearances.Commands.ClearExitDepartment;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.Inventory.Commands.FinishAssetMaintenance;
using EducationPortal.Application.Inventory.Commands.IssueAssetCustody;
using EducationPortal.Application.Inventory.Commands.RegisterInventoryUnit;
using EducationPortal.Application.Inventory.Commands.RetireInventoryUnit;
using EducationPortal.Application.Inventory.Commands.ReturnAssetCustody;
using EducationPortal.Application.Inventory.Queries.GetAssetCustodyHistory;
using EducationPortal.Application.Inventory.Queries.GetInventoryUnits;
using EducationPortal.Application.Inventory.Commands.WriteOffIssuedInventoryUnit;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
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

        // Retired for disposal: kept on the register, never issued again.
        await TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = unit });
        (await ListAsync(campus)).Single().Status.ShouldBe(InventoryStatus.Retired);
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
        await Should.ThrowAsync<EducationPortal.Application.Common.Exceptions.ValidationException>(() => TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = unit }));
        (await ListAsync(campus)).Single().Status.ShouldBe(InventoryStatus.Issued);
    }

    [Test]
    public async Task ShouldRefuseMaintenanceAndDisposalWhenTheModuleIsOff()
    {
        var school = await SetUpSchoolAsync("Inventory Disposal Off", "inventory-disposal-off.localhost", includeInventory: false);
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ModuleNotEnabledException>(() => TestApp.SendAsync(new RetireInventoryUnitCommand { UnitId = Guid.NewGuid() }));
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
}
