using EducationPortal.Application.Admissions.Commands.ChangeEnquiryStatus;
using EducationPortal.Application.Admissions.Commands.CreateAdmissionEnquiry;
using EducationPortal.Application.Dashboard.Queries.GetDashboardKpis;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using EducationPortal.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Dashboard;

/// <summary>
/// The admissions card set (EDP-50): the open-enquiries card counts enquiries that are not yet enrolled or closed, and is left out
/// when the Admissions module is off for the school.
/// </summary>
public class DashboardAdmissionsTests : TestBase
{
    [Test]
    public async Task ShouldCountOnlyOpenEnquiriesInTheAdmissionsView()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Admissions", "dashboard-admissions.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Admissions]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-admissions.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);
        var campusId = await MainCampusPublicIdAsync(school.Id);

        await TestApp.SendAsync<Guid>(PhoneEnquiry(campusId, "+15555550101", "First Child"));
        await TestApp.SendAsync<Guid>(PhoneEnquiry(campusId, "+15555550102", "Second Child"));
        var closed = await TestApp.SendAsync<Guid>(PhoneEnquiry(campusId, "+15555550103", "Third Child"));
        await TestApp.SendAsync(new ChangeEnquiryStatusCommand { EnquiryId = closed, Status = EnquiryStatus.Closed, ClosingReason = "No place in the year" });

        var admissions = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Admissions });
        admissions.Cards.Select(c => c.Key).ShouldBe([GetDashboardKpisQueryHandler.OpenEnquiriesKey]);
        admissions.Cards.Single().Value.ShouldBe(2);

        var principal = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Principal });
        // The principal sees the admissions funnel as well (EDP-50).
        principal.Cards.Select(c => c.Key).ShouldContain(GetDashboardKpisQueryHandler.OpenEnquiriesKey);
    }

    [Test]
    public async Task ShouldLeaveTheOpenEnquiriesCardOutWhenTheAdmissionsModuleIsOff()
    {
        var school = await TestApp.AddSchoolAsync("Dashboard Admissions Off", "dashboard-admissions-off.localhost");
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.HrPayroll]);
        await TestApp.RunAsUserAsync(school.Id, "admin@dashboard-admissions-off.localhost", TestApp.AdministratorPassword, [Roles.Administrator]);
        TestApp.UseTenant(school.Id);

        var admissions = await TestApp.SendAsync<DashboardKpisDto>(new GetDashboardKpisQuery { View = DashboardView.Admissions });
        admissions.Cards.ShouldBeEmpty();
    }

    private static CreateAdmissionEnquiryCommand PhoneEnquiry(Guid campus, string phone, string child) => new()
    {
        CampusId = campus,
        Level = ClassLevel.Class1,
        Channel = EnquiryChannel.Phone,
        DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-8),
        ChildName = child,
        ParentName = "Test Parent",
        Phone = phone,
    };

    private static async Task<Guid> MainCampusPublicIdAsync(int schoolId)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        TestApp.SetTenant(scope.ServiceProvider, TestApp.Resolve(TestApp.MasterSchoolId, isMaster: true));
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await context.Campuses.Where(c => c.SchoolId == schoolId && c.Kind == CampusKind.Main).Select(c => c.PublicId).SingleAsync();
    }
}
