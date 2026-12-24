using EducationPortal.Application.Fees.Commands.AccrueLateFines;
using EducationPortal.Application.Fees.Commands.BillFees;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Application.Fees.Queries.GetFeeInvoices;
using EducationPortal.Application.FunctionalTests.Infrastructure;
using EducationPortal.Domain.Enums;
using Shouldly;

namespace EducationPortal.Application.FunctionalTests.Fees;

/// <summary>The overdue-only filter of the fee invoice list (EDP-41).</summary>
public class FeeInvoiceOverdueFilterTests : TestBase
{
    [Test]
    public async Task ShouldListOnlyTheOverdueInvoicesWhenOverdueOnlyIsSet()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Overdue Filter", "overdue-filter.localhost");
        await CollectFeePaymentTests.AdmitAsync("Ali", "Khan", "+15555550931", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });
        await TestApp.SendAsync<int>(new AccrueLateFinesCommand());

        var overdue = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus, OverdueOnly = true });

        overdue.ShouldHaveSingleItem().Status.ShouldBe(FeeInvoiceStatus.Overdue);
    }

    [Test]
    public async Task ShouldListNoInvoicesWhenNoneIsOverdueYet()
    {
        var (_, campus) = await CollectFeePaymentTests.SetUpSchoolAsync("Not Overdue", "not-overdue-filter.localhost");
        await CollectFeePaymentTests.AdmitAsync("Sara", "Noor", "+15555550932", "Class 1", campus);
        await TestApp.SendAsync<BillFeesResult>(new BillFeesCommand { CampusId = campus, AcademicYear = "2026-27", BillingPeriod = "2026-04" });

        var overdue = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus, OverdueOnly = true });
        var all = await TestApp.SendAsync<IReadOnlyList<FeeInvoiceDto>>(new GetFeeInvoicesQuery { CampusId = campus });

        overdue.ShouldBeEmpty();
        all.ShouldHaveSingleItem();
    }
}
