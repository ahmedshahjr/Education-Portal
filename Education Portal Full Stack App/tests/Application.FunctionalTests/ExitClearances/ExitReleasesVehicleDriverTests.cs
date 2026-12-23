using EducationPortal.Application.ExitClearances.Commands.CompleteExitClearance;
using EducationPortal.Application.ExitClearances.Commands.StartExitClearance;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.HrPayroll.Commands.RecordStaffClearance;
using EducationPortal.Application.HrPayroll.Commands.UpdateStaffClearanceStatus;
using EducationPortal.Application.Transport.Commands.AssignVehicleDriver;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Domain.Constants;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.ExitClearances;

/// <summary>
/// Completing an exit removes the leaver as the driver of every vehicle (EDP-54). Students keep their stops, and a vehicle
/// with no driver is left alone.
/// </summary>
public class ExitReleasesVehicleDriverTests : TestBase
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Staff, ModuleCode.HrPayroll, ModuleCode.AcademicSetup, ModuleCode.Students, ModuleCode.Transport]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return school;
    }

    [Test]
    public async Task ShouldClearTheLeaverAsDriverWhenTheExitCompletes()
    {
        var school = await SetUpSchoolAsync("Exit Driver", "exit-driver.localhost");
        var campus = await TestApp.MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var driver = await TestApp.PersonAsync(school.Id, "Imran", UserType.Staff, "Driver");
        await ClearAsync(campus, driver, ClearanceType.DrivingLicence);
        await ClearAsync(campus, driver, ClearanceType.PoliceClearance);

        var vehicle = await CreateVehicleAsync(campus, "EXIT-1");
        await TestApp.SendAsync(new AssignVehicleDriverCommand { VehicleId = vehicle, DriverId = driver });
        (await VehicleAsync(school.Id, vehicle)).DriverUserDetailsId.ShouldNotBeNull();

        var exit = await TestApp.SendAsync<Guid>(new StartExitClearanceCommand
        {
            CampusId = campus,
            StaffId = driver,
            Type = ExitType.Resignation,
            ExitDate = new DateOnly(2027, 6, 30),
            Reason = "Resigned to join another school",
        });
        await TestApp.SendAsync(new CompleteExitClearanceCommand { ExitId = exit });

        var after = await VehicleAsync(school.Id, vehicle);
        after.DriverUserDetailsId.ShouldBeNull();
        after.SeatCapacity.ShouldBe(20);
    }

    /// <summary>Reads a vehicle inside its own school, so the tenant filters apply as they do in the app.</summary>
    private static async Task<Vehicle> VehicleAsync(int schoolId, Guid publicId)
    {
        using var scope = EducationPortal.Application.FunctionalTests.FunctionalTestSetup.ScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(schoolId));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Vehicles.SingleAsync(v => v.PublicId == publicId);
    }

    private static async Task<Guid> CreateVehicleAsync(Guid campus, string plate) =>
        await TestApp.SendAsync<Guid>(new CreateVehicleCommand
        {
            CampusId = campus,
            PlateNumber = plate,
            SeatCapacity = 20,
            FitnessExpiry = Today.AddYears(1),
            InsuranceExpiry = Today.AddYears(1),
        });

    private static async Task ClearAsync(Guid campus, Guid staff, ClearanceType type)
    {
        var id = await TestApp.SendAsync<Guid>(new RecordStaffClearanceCommand { StaffId = staff, CampusId = campus, Type = type });
        await TestApp.SendAsync(new UpdateStaffClearanceStatusCommand { Id = id, Status = ClearanceStatus.Verified, ExpiryDate = Today.AddYears(1) });
    }
}
