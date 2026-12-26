using EducationPortal.Application.Academics.Commands.EnrolStudent;
using EducationPortal.Application.Academics.Commands.TransferStudent;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.StudentAdmissions.Commands.CreateStudentAdmission;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Academics;

/// <summary>
/// A mid-year transfer of an active enrolment to another class of the school (EDP-30): the old enrolment is closed as Transferred,
/// the new one points back to it, the seats move, and a transfer to a class the student is already in, to a full class, or to
/// another school's class is refused.
/// </summary>
public class TransferStudentTests : TestBase
{
    [Test]
    public async Task ShouldCloseTheOldEnrolmentAndChainTheNewOneAndMoveTheSeats()
    {
        var setUp = await SetUpAsync("Transfer Chain", "transfer-chain.localhost");
        var ali = await EnrolAsync(setUp, "Ali", setUp.FirstClass);

        var next = await TestApp.SendAsync<Guid>(new TransferStudentCommand { EnrolmentId = ali, ClassOfferingId = setUp.SecondClass });

        var (previous, current) = await ChainAsync(ali, next);
        previous.Status.ShouldBe(EnrolmentStatus.Transferred);
        current.Status.ShouldBe(EnrolmentStatus.Active);
        current.PreviousEnrolmentId.ShouldBe(previous.Id);
        (await SeatsAsync(setUp.FirstClass)).ShouldBe(30);
        (await SeatsAsync(setUp.SecondClass)).ShouldBe(29);
    }

    [Test]
    public async Task ShouldRefuseATransferToTheClassTheStudentIsAlreadyIn()
    {
        var setUp = await SetUpAsync("Transfer Same", "transfer-same.localhost");
        var ali = await EnrolAsync(setUp, "Ali", setUp.FirstClass);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new TransferStudentCommand { EnrolmentId = ali, ClassOfferingId = setUp.FirstClass }));
    }

    [Test]
    public async Task ShouldRefuseATransferToAFullClass()
    {
        var setUp = await SetUpAsync("Transfer Full", "transfer-full.localhost");
        var ali = await EnrolAsync(setUp, "Ali", setUp.FirstClass);
        var full = await AddOfferingAsync(setUp, ClassLevel.Class3, seatsTotal: 1, seatsAvailable: 0);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new TransferStudentCommand { EnrolmentId = ali, ClassOfferingId = full }));
    }

    [Test]
    public async Task ShouldRefuseAClassOfAnotherSchool()
    {
        var setUp = await SetUpAsync("Transfer Mine", "transfer-mine.localhost");
        var ali = await EnrolAsync(setUp, "Ali", setUp.FirstClass);
        var theirs = await SetUpAsync("Transfer Theirs", "transfer-theirs.localhost");
        TestApp.UseTenant(setUp.School.Id);

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new TransferStudentCommand { EnrolmentId = ali, ClassOfferingId = theirs.FirstClass }));
    }

    private sealed record TransferSetUp(EntityIds School, int CampusId, Guid FirstClass, Guid SecondClass);

    private static async Task<TransferSetUp> SetUpAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.AcademicSetup, ModuleCode.Students]);
        await TestApp.RunAsUserAsync(school.Id, $"admin@{domain}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var campusId = await TestApp.MainCampusIdAsync(school.Id);
        var first = ClassOffering.Create(school.Id, campusId, ClassLevel.Class1, "2026-27", 1000m, null, "PKR", 30, 30, AdmissionStatus.Open, true);
        await TestApp.AddAsync(first);
        var setUp = new TransferSetUp(school, campusId, first.PublicId, Guid.Empty);
        var second = await AddOfferingAsync(setUp, ClassLevel.Class2, seatsTotal: 30, seatsAvailable: 30);
        return setUp with { SecondClass = second };
    }

    private static async Task<Guid> AddOfferingAsync(TransferSetUp setUp, ClassLevel level, int seatsTotal, int seatsAvailable)
    {
        var offering = ClassOffering.Create(setUp.School.Id, setUp.CampusId, level, "2026-27", 1000m, null, "PKR", seatsTotal, seatsAvailable, AdmissionStatus.Open, true);
        await TestApp.AddAsync(offering);
        return offering.PublicId;
    }

    private static async Task<Guid> EnrolAsync(TransferSetUp setUp, string firstName, Guid classOffering)
    {
        var student = await TestApp.SendAsync<Guid>(new CreateStudentAdmissionCommand
        {
            FirstName = firstName,
            LastName = "Test",
            DateOfBirth = new DateOnly(2015, 4, 1),
            Gender = Gender.Female,
            FatherName = "Test Father",
            Nationality = "Pakistani",
            Address = "1 Test Road",
            City = "Lahore",
            ClassApplied = "Class 1",
            GuardianPhone = "+15555550100",
            AdmissionDate = DateOnly.FromDateTime(DateTime.UtcNow),
        });
        return await TestApp.SendAsync<Guid>(new EnrolStudentCommand { StudentId = student, ClassOfferingId = classOffering });
    }

    private static async Task<(Enrolment Previous, Enrolment Current)> ChainAsync(Guid previousPublicId, Guid currentPublicId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var current = await context.Enrolments.AsNoTracking().SingleAsync(e => e.PublicId == currentPublicId);
        var previous = await context.Enrolments.AsNoTracking().SingleAsync(e => e.PublicId == previousPublicId);
        return (previous, current);
    }

    private static async Task<int> SeatsAsync(Guid classOffering)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.ClassOfferings.Where(o => o.PublicId == classOffering).Select(o => o.SeatsAvailable).SingleAsync();
    }
}
