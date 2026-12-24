using EducationPortal.Application.Admissions.Commands.ApproveAndEnrolEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Admissions.Commands.CreateSchoolDocument;
using EducationPortal.Application.Admissions.Commands.RecordEnquiryDocument;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Application.SchoolPublicPage.Commands.CreateClassOffering;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using EducationPortal.Web.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Communication;

/// <summary>
/// The provisional admission deadline reminders (EDP-29): a child whose deadline is within seven days gets one in-app reminder
/// to the school's administrator, a second run queues nothing new, a deadline further away gets none, a fully documented child
/// gets none, and a reminder only goes to the child's own school. The reminder runs in the outbox job as the master tenant.
/// </summary>
public class ProvisionalDeadlineReminderTests : TestBase
{
    [Test]
    public async Task ShouldQueueOneInAppReminderForADeadlineWithinSevenDaysAndNotTwice()
    {
        var school = await SetUpSchoolAsync("Deadline One", "deadline-one.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ProvisionalChildAsync(school.Id, campus, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5));

        await RunJobAsync();
        await RunJobAsync();

        var reminders = await ProvisionalRemindersAsync();
        reminders.Count.ShouldBe(1);
        reminders[0].SchoolId.ShouldBe(school.Id);
        reminders[0].Channel.ShouldBe(OutboxChannel.InApp);
    }

    [Test]
    public async Task ShouldNotRemindWhileTheDeadlineIsMoreThanSevenDaysAway()
    {
        var school = await SetUpSchoolAsync("Deadline Two", "deadline-two.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        await ProvisionalChildAsync(school.Id, campus, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30));

        await RunJobAsync();

        (await ProvisionalRemindersAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotRemindAChildWhoIsFullyDocumented()
    {
        var school = await SetUpSchoolAsync("Deadline Three", "deadline-three.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        TestApp.UseTenant(school.Id);
        var report = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = report });
        var offering = await ClassOfferingAsync(school.Id, campus);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand { EnquiryId = enquiry, ClassOfferingId = offering, FirstName = "Test", LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567" });

        await RunJobAsync();

        (await ProvisionalRemindersAsync()).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldSendTheReminderOnlyToTheChildsOwnSchool()
    {
        var one = await SetUpSchoolAsync("Deadline Four", "deadline-four.localhost");
        var two = await SetUpSchoolAsync("Deadline Five", "deadline-five.localhost");
        var campusOfTwo = await MainCampusPublicIdAsync(two.Id);
        await ProvisionalChildAsync(two.Id, campusOfTwo, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3));

        await RunJobAsync();

        var reminders = await ProvisionalRemindersAsync();
        reminders.Count.ShouldBe(1);
        reminders[0].SchoolId.ShouldBe(two.Id);
        reminders.Where(r => r.SchoolId == one.Id).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldStopRemindingOnceTheMissingDocumentArrives()
    {
        var school = await SetUpSchoolAsync("Deadline Six", "deadline-six.localhost");
        var campus = await MainCampusPublicIdAsync(school.Id);
        var (document, enquiry) = await ProvisionalChildAsync(school.Id, campus, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3));
        TestApp.UseTenant(school.Id);
        await TestApp.SendAsync<Guid>(new RecordEnquiryDocumentCommand { EnquiryId = enquiry, DocumentId = document });

        await RunJobAsync();

        (await ProvisionalRemindersAsync()).ShouldBeEmpty();
    }

    /// <summary>Runs the outbox job once as the master tenant: it queues the reminders and then dispatches them.</summary>
    private static async Task RunJobAsync() =>
        await OutboxDispatchJob.RunAsMasterAsync(FunctionalTestSetup.ScopeFactory, DateTimeOffset.UtcNow, CancellationToken.None);

    private static async Task<List<OutboxMessage>> ProvisionalRemindersAsync()
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.OutboxMessages.Where(o => o.SourceKey.StartsWith("provisional:")).ToListAsync();
    }

    /// <summary>A child admitted provisionally with one document still missing, due on <paramref name="until"/>.</summary>
    private static async Task<(Guid Document, Guid Enquiry)> ProvisionalChildAsync(int schoolId, Guid campus, DateOnly until)
    {
        TestApp.UseTenant(schoolId);
        var document = await TestApp.SendAsync<Guid>(new CreateSchoolDocumentCommand { Name = "Previous school report", IsCritical = false });
        var enquiry = await TestApp.SendAsync<Guid>(PhoneEnquiry(campus));
        var offering = await ClassOfferingAsync(schoolId, campus);
        await TestApp.SendAsync<Guid>(new ApproveAndEnrolEnquiryCommand
        {
            EnquiryId = enquiry,
            ClassOfferingId = offering,
            FirstName = "Test",
            LastName = "Child", DateOfBirth = new DateOnly(2015, 4, 1), Gender = Gender.Female, FatherName = "Test Father", Nationality = "Pakistani", Address = "1 Test Road", City = "Lahore", GuardianPhone = "+923001234567",
            ProvisionalUntil = until,
        });
        return (document, enquiry);
    }

    private static async Task<EntityIds> SetUpSchoolAsync(string name, string domain)
    {
        var school = await TestApp.AddSchoolAsync(name, domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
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

    private static async Task<Guid> ClassOfferingAsync(int schoolId, Guid campus)
    {
        TestApp.UseTenant(schoolId);
        return await TestApp.SendAsync<Guid>(new CreateClassOfferingCommand
        {
            CampusId = campus,
            Level = ClassLevel.Class1,
            AcademicYear = "2026-27",
            MonthlyFee = 1000,
            CurrencyCode = "USD",
            SeatsTotal = 2,
            SeatsAvailable = 2,
            Status = AdmissionStatus.Open,
            ShowFee = true,
        });
    }

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = "Test Child",
        ParentName = "Test Parent",
        Phone = "+15555550100",
    };
}
