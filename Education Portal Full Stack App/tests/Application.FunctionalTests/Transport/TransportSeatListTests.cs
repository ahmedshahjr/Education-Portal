using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Application.Transport.Commands.AddRouteStop;
using EducationPortal.Application.Transport.Commands.AllocateStudentToStop;
using EducationPortal.Application.Transport.Commands.AssignRouteVehicle;
using EducationPortal.Application.Transport.Commands.CreateTransportRoute;
using EducationPortal.Application.Transport.Commands.CreateVehicle;
using EducationPortal.Application.Transport.Common;
using EducationPortal.Application.Transport.Queries.GetTransportAllocations;
using EducationPortal.Application.Transport.Queries.GetTransportRouteDetail;
using EducationPortal.Application.Transport.Queries.GetTransportRoutes;
using EducationPortal.Application.Transport.Queries.GetVehicles;
using EducationPortal.Application.Users.Commands.SetPersonCampuses;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Transport;

/// <summary>The columns of the transport lists, and who can be seated (EDP-71).</summary>
public class TransportSeatListTests : TestBase
{
    private const string SchoolDomain = "seat-list.localhost";
    private static readonly DateOnly Admitted = new(2026, 4, 1);

    [Test]
    public async Task ShouldSeatAnEnrolledStudentWithoutACampusAssignmentAndListTheirClassAndTheCurrency()
    {
        var (_, campus) = await SetUpSchoolAsync(ModuleCode.Transport);
        var offering = await ClassOfferingAsync(campus);
        var vehicle = await TestApp.SendAsync<Guid>(new CreateVehicleCommand
        {
            CampusId = campus,
            PlateNumber = "SEA-1",
            SeatCapacity = 3,
            FitnessExpiry = new DateOnly(2027, 6, 30),
            InsuranceExpiry = new DateOnly(2027, 3, 31),
        });
        var route = await TestApp.SendAsync<Guid>(new CreateTransportRouteCommand { CampusId = campus, Name = "Column loop" });
        var stop = await TestApp.SendAsync<Guid>(new AddRouteStopCommand { RouteId = route, Name = "Gate", PickupTime = new TimeOnly(7, 0), Sequence = 1, MonthlyFee = 150m, DropOffTime = new TimeOnly(14, 15) });
        await TestApp.SendAsync(new AssignRouteVehicleCommand { RouteId = route, VehicleId = vehicle });
        var rider = await AdmitAndEnrolAsync(offering, campus, "Sara", "Malik");
        await TestApp.SendAsync(new SetPersonCampusesCommand { PersonId = rider, CampusIds = [] });

        await TestApp.SendAsync<Guid>(new AllocateStudentToStopCommand { RouteId = route, StopId = stop, StudentId = rider });

        var seat = (await TestApp.SendAsync<IReadOnlyList<TransportAllocationDto>>(new GetTransportAllocationsQuery { CampusId = campus })).Single();
        seat.Level.ShouldBe(ClassLevel.Class1);
        seat.SectionName.ShouldBeNull();
        seat.CurrencyCode.ShouldBe("AED");
        seat.CurrencyDecimals.ShouldBe(2);
        (await TestApp.SendAsync<IReadOnlyList<VehicleDto>>(new GetVehiclesQuery { CampusId = campus })).Single().RouteNames.ShouldBe("Column loop");
        (await TestApp.SendAsync<IReadOnlyList<TransportRouteDto>>(new GetTransportRoutesQuery { CampusId = campus })).Single().StopCount.ShouldBe(1);
        var detail = await TestApp.SendAsync<TransportRouteDetailDto>(new GetTransportRouteDetailQuery { RouteId = route });
        detail.Stops.Single().DropOffTime.ShouldBe(new TimeOnly(14, 15));
    }

    private static async Task<(EntityIds School, Guid Campus)> SetUpSchoolAsync(params ModuleCode[] alsoSubscribed)
    {
        await TestApp.RunAsAdministratorAsync();
        var country = await TestApp.AddCountryAsync("AE", "Seat List", ["en"], "en", "Asia/Dubai", "AED");
        var school = await TestApp.AddSchoolAsync("Seat List", SchoolDomain, country.Id);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Students, ModuleCode.AcademicSetup, ModuleCode.UsersRoles, .. alsoSubscribed]);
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
