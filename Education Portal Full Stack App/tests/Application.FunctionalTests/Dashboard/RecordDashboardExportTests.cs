using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Dashboard.Commands.RecordDashboardExport;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Dashboard;

/// <summary>Exporting the dashboard figures is written to the security audit log (SEC-LOG-03, EDP-50).</summary>
public class RecordDashboardExportTests : TestBase
{
    [Test]
    public async Task ShouldWriteTheExportToTheSecurityAuditLog()
    {
        var (school, userId) = await SignInAdministratorAsync("Export Audit", "export-audit.localhost");

        await TestApp.SendAsync(new RecordDashboardExportCommand { Format = DashboardExportFormat.Pdf });

        var entry = (await ExportEventsAsync(userId)).ShouldHaveSingleItem();
        entry.ActorSchoolId.ShouldBe(school);
        entry.Details.ShouldNotBeNull().ShouldStartWith("format=Pdf;cards=");
    }

    [Test]
    public async Task ShouldRefuseAReversedPeriodAndAnUnknownFormat()
    {
        var (_, userId) = await SignInAdministratorAsync("Export Invalid", "export-invalid.localhost");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordDashboardExportCommand
        {
            Format = DashboardExportFormat.Csv,
            FromDate = new DateOnly(2026, 2, 1),
            ToDate = new DateOnly(2026, 1, 1),
        }));
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new RecordDashboardExportCommand { Format = 0 }));

        (await ExportEventsAsync(userId)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldNotRecordAnExportForAnotherSchoolsCampus()
    {
        var (other, _) = await SignInAdministratorAsync("Export Other", "export-other.localhost");
        var otherCampus = await TestApp.MainCampusPublicIdAsync(other);
        var (_, userId) = await SignInAdministratorAsync("Export Mine", "export-mine.localhost");

        await Should.ThrowAsync<NotFoundException>(() => TestApp.SendAsync(new RecordDashboardExportCommand { Format = DashboardExportFormat.Csv, CampusId = otherCampus }));

        (await ExportEventsAsync(userId)).ShouldBeEmpty();
    }

    [Test]
    public async Task ShouldRefuseAnUnauthenticatedCaller()
    {
        var school = await TestApp.AddSchoolAsync("Export Anonymous", "export-anonymous.localhost");
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<UnauthorizedAccessException>(() => TestApp.SendAsync(new RecordDashboardExportCommand { Format = DashboardExportFormat.Csv }));
    }

    private static async Task<(int SchoolId, string UserId)> SignInAdministratorAsync(string name, string host)
    {
        var school = await TestApp.AddSchoolAsync(name, host);
        await TestApp.SubscribeAsync(school.Id, []);
        var userId = await TestApp.RunAsUserAsync(school.Id, $"admin@{host}", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        return (school.Id, userId!);
    }

    /// <summary>This account's export events. The audit table is append-only and kept between tests, so it is filtered by actor.</summary>
    private static async Task<List<SecurityAuditEvent>> ExportEventsAsync(string userId) =>
        (await TestApp.FindAuditEventsAsync(userId)).Where(e => e.EventType == SecurityAuditEventType.DashboardExported).ToList();
}
