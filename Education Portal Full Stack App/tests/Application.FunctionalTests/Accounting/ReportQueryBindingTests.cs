using System.Net;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Accounting;

/// <summary>
/// The accounting screens over HTTP (EDP-46, EDP-47): the generated client sends a day as an ISO date-time, which each report
/// accepts, and a statement without a type is a bad request.
/// </summary>
public class ReportQueryBindingTests : TestBase
{
    private const string Domain = "report-binding.localhost";
    private const string Email = "admin@report-binding.localhost";
    private const string Day = "2026-12-28T00:00:00.000Z";

    [Test]
    public async Task ShouldReadTheDaysTheScreensSend()
    {
        using var admin = await SignInAsync();

        foreach (var path in new[]
        {
            $"/api/FinancialStatements?kind=TrialBalance&from={Day}&to={Day}",
            $"/api/FinancialStatements/export?kind=BalanceSheet&from={Day}&to={Day}",
            $"/api/PostingQueue?from={Day}&to={Day}",
            "/api/JournalVouchers",
            $"/api/Accounting/reconciliation?asAt={Day}",
        })
        {
            using var response = await admin.GetAsync(path);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
        }
    }

    [Test]
    public async Task ShouldRefuseAStatementWithoutAType()
    {
        using var admin = await SignInAsync();

        using var response = await admin.GetAsync($"/api/FinancialStatements?from={Day}&to={Day}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static async Task<HttpSession> SignInAsync()
    {
        await TestApp.RunAsAdministratorAsync();
        var school = await TestApp.AddSchoolAsync("Report Binding", Domain);
        await TestApp.SubscribeAsync(school.Id, [ModuleCode.Accounting]);
        await TestApp.RunAsUserAsync(school.Id, Email, TestApp.AdministratorPassword, [Roles.Administrator]);
        var session = TestHttp.CreateDevelopmentSession(Domain);
        using var signIn = await session.SignInAsync(Email, TestApp.AdministratorPassword);
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        return session;
    }
}
