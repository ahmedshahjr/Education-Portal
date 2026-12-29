using EducationPortal.Application.Fees.Queries.GetFeeInvoiceDetail;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Application.Fees.Commands.WaiveLateFine;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>Waiving a late fine (EDP-41): the fine goes, no sweep brings it back, and the denial cases.</summary>
public class WaiveLateFineTests : TestBase
{
    [Test]
    public async Task ShouldRemoveTheFineAndKeepItRemovedAfterTheNextSweep()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Waive Fine", "waive-fine.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550941", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        await TestApp.SendAsync<int>(new AccrueLateFinesCommand { Now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero) });
        var fined = await CollectFeePaymentTests.InvoiceAsync(invoice.Id);
        fined.LateFine.ShouldBeGreaterThan(0m);

        await TestApp.SendAsync(Waive(invoice.Id, "Bank was closed"));
        await TestApp.SendAsync<int>(new AccrueLateFinesCommand { Now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero) });

        var after = await CollectFeePaymentTests.InvoiceAsync(invoice.Id);
        after.LateFine.ShouldBe(0m);
        after.Balance.ShouldBe(after.Net);
        after.Status.ShouldBe(FeeInvoiceStatus.Overdue);
    }

    [Test]
    public async Task ShouldLogEachChangeOfTheLateFineOnTheInvoice()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Fine Log", "fine-log.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sara", "Noor", "+15555550944", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");
        var sweep = new AccrueLateFinesCommand { Now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero) };
        await TestApp.SendAsync<int>(sweep);
        await TestApp.SendAsync<int>(sweep);
        var fine = (await CollectFeePaymentTests.InvoiceAsync(invoice.Id)).LateFine;

        await TestApp.SendAsync(Waive(invoice.Id, "Bank was closed"));

        var detail = await TestApp.SendAsync<FeeInvoiceDetailDto>(new GetFeeInvoiceDetailQuery { InvoiceId = invoice.Id });
        detail.LateFineLog.Select(entry => (entry.From, entry.To)).ShouldBe([(0m, fine), (fine, 0m)]);
    }

    [Test]
    public async Task ShouldRefuseWaivingWhenThereIsNoFine()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Waive None", "waive-none.localhost");
        await CollectFeePaymentTests.AdmitAsync("Omar", "Ali", "+15555550942", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(Waive(invoice.Id, "Nothing to waive")));
    }

    [Test]
    public async Task ShouldRefuseAWaiverFromAUserWithoutAccessToTheInvoicesCampus()
    {
        var (school, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Waive Denied", "waive-denied.localhost");
        await CollectFeePaymentTests.AdmitAsync("Noor", "Saad", "+15555550943", "Class 1", campus);
        var invoice = await CollectFeePaymentTests.BillOneInvoiceAsync(campus, "2026-04");

        var userId = await TestApp.RunAsUserAsync(school.Id, "clerk@waive-denied.localhost", TestApp.AdministratorPassword, []);
        await CollectFeePaymentTests.GiveApproveWithoutCampusAsync(school.Id, userId);
        TestApp.UseTenant(school.Id);

        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(Waive(invoice.Id, "Not my campus")));
    }

    [Test]
    public async Task ShouldRefuseABlankReason()
    {
        var validator = new WaiveLateFineCommandValidator();

        var result = await validator.ValidateAsync(Waive(Guid.NewGuid(), "   "));

        result.IsValid.ShouldBeFalse();
    }

    private static WaiveLateFineCommand Waive(Guid invoiceId, string reason) => new() { InvoiceId = invoiceId, Reason = reason };
}
