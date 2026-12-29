using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Fees.Commands.CollectFeePayment;
using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The invoice detail (EDP-41): its fee head lines and the receipts against it, for a campus the user may see.</summary>
public class FeeInvoiceDetailTests : TestBase
{
    [Test]
    public async Task ShouldSendTheDecimalsOfTheSchoolCurrencyWithEachInvoice()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Three Decimals", "three-decimals.localhost");
        await CollectFeePaymentTests.AdmitAsync("Huda", "Sami", "+15555550945", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await SetCurrencyDecimalsAsync("Three Decimals", 3);

        var detail = await TestApp.SendAsync<FeeInvoiceDetailDto>(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id });

        detail.CurrencyDecimals.ShouldBe(3);
        (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).CurrencyDecimals.ShouldBe(3);
    }

    [Test]
    public async Task ShouldReturnTheLinesAndTheReceiptsOfTheInvoice()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Invoice Detail", "invoice-detail.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550921", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<CollectFeePaymentResult>(CollectFeePaymentTests.Payment(invoice.Id, 400m));

        var detail = await TestApp.SendAsync<FeeInvoiceDetailDto>(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id });

        detail.Number.ShouldBe(invoice.Number);
        detail.StudentName.ShouldBe("Ali Khan");
        detail.Balance.ShouldBe(600m);
        detail.Lines.ShouldNotBeEmpty();
        detail.Lines.Sum(l => l.Net).ShouldBe(detail.Net);
        detail.Receipts.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            r => r.Amount.ShouldBe(400m),
            r => r.Number.ShouldStartWith("RCP-"));
    }

    [Test]
    public async Task ShouldRefuseTheDetailFromAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Detail Denied", "detail-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550922", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@detail-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id }));
    }

    private static async Task SetCurrencyDecimalsAsync(string countryName, int decimals)
    {
        using var scope = FunctionalTestSetup.SetupScopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var country = await context.Countries.SingleAsync(c => c.Name == countryName);
        country.SetRegionalSettings(decimals, null, DayOfWeek.Monday, [DayOfWeek.Saturday, DayOfWeek.Sunday]);
        await context.SaveChangesAsync(CancellationToken.None);
    }
}
