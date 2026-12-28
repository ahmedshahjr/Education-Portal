using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.Hostel.Commands.AllocateHostelBed;
using EducationPortal.Application.Hostel.Commands.CreateHostelBuilding;
using EducationPortal.Application.Hostel.Commands.CreateHostelRoom;
using EducationPortal.Application.Hostel.Common;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.StudentStatusChanges.Commands.ChangeStudentStatus;
using EducationPortal.Application.Transport.Commands.AddRouteStop;
using EducationPortal.Application.Transport.Commands.AllocateStudentToStop;
using EducationPortal.Application.Transport.Commands.AssignRouteVehicle;
using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Hostel;

/// <summary>
/// The hostel boarding charge (EDP-72): a room with a monthly rate bills each boarder that month through Fees, under the HOSTEL fee head.
/// A room without a rate is not billed. Needs the Hostel and Fees modules.
/// </summary>
public class HostelBoardingChargeTests : TestBase
{
    private const string SchoolDomain = "boarding-charge.localhost";
    private const string Period = "2026-04";
    private static readonly DateOnly Admitted = new(2026, 4, 1);

    [Test]
    public async Task ShouldBillABoarderTheRoomsMonthlyRateUnderTheHostelFeeHead()
    {
        var (school, campus) = await SetUpSchoolAsync();
        var offering = await ClassOfferingAsync(campus);
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Rate House", GenderPolicy = SchoolGenderPolicy.CoEducation });
        var room = await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = "R-1", BedCapacity = 2, MonthlyRate = 150m });
        var boarder = await AdmitAndEnrolAsync(offering, campus, "Ali", "Khan");
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = boarder, StartDate = Admitted });

        var billed = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = Period });

        billed.Created.ShouldBe(1);
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = Period });
        invoices.Count.ShouldBe(1);
        invoices[0].Gross.ShouldBe(150m);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var head = await context.FeeHeads.SingleAsync(h => h.Code == HostelBoardingCharges.FeeHeadCode);
        head.Name.ShouldBe(HostelBoardingCharges.FeeHeadName);
    }

    [Test]
    public async Task ShouldBillABoarderWhoHasNoCampusAssignment()
    {
        var (_, campus) = await SetUpSchoolAsync();
        var offering = await ClassOfferingAsync(campus);
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Unassigned House", GenderPolicy = SchoolGenderPolicy.CoEducation });
        var room = await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = "R-1", BedCapacity = 2, MonthlyRate = 150m });
        var boarder = await AdmitAndEnrolAsync(offering, campus, "Bilal", "Raza");
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = boarder, StartDate = Admitted });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = boarder, CampusIds = [] });

        var billed = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = Period });

        billed.Created.ShouldBe(1);
    }

    [Test]
    public async Task ShouldFreeTheTransportSeatOfAStudentWhoIsWithdrawn()
    {
        var (school, campus) = await SetUpSchoolAsync(ModuleCode.Transport);
        var offering = await ClassOfferingAsync(campus);
        var vehicle = await TestApp.SendAsync<Guid>(new CreateVehicleCommand
        {
            CampusId = campus,
            PlateNumber = "WDR-1",
            SeatCapacity = 1,
            FitnessExpiry = new DateOnly(2027, 6, 30),
            InsuranceExpiry = new DateOnly(2027, 3, 31),
        });
        var route = await TestApp.SendAsync<Guid>(new CreateTransportRouteCommand { CampusId = campus, Name = "Leaver loop" });
        var stop = await TestApp.SendAsync<Guid>(new AddRouteStopCommand { RouteId = route, Name = "Gate", PickupTime = new TimeOnly(7, 0), Sequence = 1 });
        await TestApp.SendAsync(new AssignRouteVehicleCommand { RouteId = route, VehicleId = vehicle });
        var rider = await AdmitAndEnrolAsync(offering, campus, "Sara", "Malik");
        await TestApp.SendAsync<Guid>(new AllocateStudentToStopCommand { RouteId = route, StopId = stop, StudentId = rider });

        await TestApp.SendAsync<StudentStatusChangeDto>(new ChangeStudentStatusCommand
        {
            StudentId = rider,
            Status = StudentStatus.Withdrawn,
            Reason = "Moved away",
            EffectiveDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.StudentTransportAllocations.CountAsync(a => a.EndedOn == null)).ShouldBe(0);

        // The withdrawn student cannot be seated again.
        await Should.ThrowAsync<ValidationException>(() =>
            TestApp.SendAsync<Guid>(new AllocateStudentToStopCommand { RouteId = route, StopId = stop, StudentId = rider }));
    }

    [Test]
    public async Task ShouldNotBillABoarderInARoomWithoutAMonthlyRate()
    {
        var (_, campus) = await SetUpSchoolAsync();
        var offering = await ClassOfferingAsync(campus);
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Free House", GenderPolicy = SchoolGenderPolicy.CoEducation });
        var room = await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = "F-1", BedCapacity = 1 });
        var boarder = await AdmitAndEnrolAsync(offering, campus, "Sara", "Ahmed");
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = boarder, StartDate = Admitted });

        var billed = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = Period });

        billed.Created.ShouldBe(0);
    }

    [Test]
    public async Task ShouldRefuseANegativeMonthlyRate()
    {
        var (_, campus) = await SetUpSchoolAsync();
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Negative House", GenderPolicy = SchoolGenderPolicy.CoEducation });

        var error = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new CreateHostelRoomCommand
        {
            BuildingId = building,
            RoomNumber = "N-1",
            BedCapacity = 1,
            MonthlyRate = -1m,
        }));

        error.Errors.ShouldContainKey("MonthlyRate");
    }

    [Test]
    public async Task ShouldBillTheBuildingsMealRateAsASeparateMessLine()
    {
        var (school, campus) = await SetUpSchoolAsync();
        var offering = await ClassOfferingAsync(campus);
        var building = await TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand { CampusId = campus, Name = "Meal House", GenderPolicy = SchoolGenderPolicy.CoEducation, MonthlyMessRate = 80m });
        var room = await TestApp.SendAsync<Guid>(new CreateHostelRoomCommand { BuildingId = building, RoomNumber = "M-1", BedCapacity = 1, MonthlyRate = 150m });
        var boarder = await AdmitAndEnrolAsync(offering, campus, "Hina", "Shah");
        await TestApp.SendAsync<Guid>(new AllocateHostelBedCommand { RoomId = room, StudentId = boarder, StartDate = Admitted });

        var billed = await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = Period });

        billed.Created.ShouldBe(1);
        var invoices = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { BillingPeriod = Period });
        invoices[0].Gross.ShouldBe(230m);

        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(school.Id, isMaster: false));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.FeeHeads.SingleAsync(h => h.Code == HostelMealCharges.FeeHeadCode)).Name.ShouldBe(HostelMealCharges.FeeHeadName);
    }

    [Test]
    public async Task ShouldRefuseANegativeMealRate()
    {
        var (_, campus) = await SetUpSchoolAsync();

        var error = await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync<Guid>(new CreateHostelBuildingCommand
        {
            CampusId = campus,
            Name = "Negative Meals",
            GenderPolicy = SchoolGenderPolicy.CoEducation,
            MonthlyMessRate = -1m,
        }));

        error.Errors.ShouldContainKey("MonthlyMessRate");
    }

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(params ModuleCode[] alsoSubscribed)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", "Boarding Charge", ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync("Boarding Charge", SchoolDomain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.Hostel, ModuleCode.Fees, ModuleCode.UsersRoles, .. alsoSubscribed]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{SchoolDomain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        return (school, await CampusOfAsync(school.Id));
    }

    private static async Task<Guid> ClassOfferingAsync(Guid campus) =>
        await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "AED",
            SeatsTotal = 30,
            SeatsAvailable = 30,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });

    private static async Task<Guid> AdmitAndEnrolAsync(Guid offering, Guid campus, string firstName, string lastName)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = lastName,
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Male,
            FatherName = "Test Father",
            Nationality = "Emirati",
            Address = "1 Test Road",
            City = "Dubai",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550600",
            AdmissionDate = Admitted,
        });
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = student, CampusIds = [campus] });
        await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = offering });
        return student;
    }

    private static async Task<Guid> CampusOfAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
