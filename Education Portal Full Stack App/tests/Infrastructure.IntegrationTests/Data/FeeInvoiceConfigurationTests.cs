using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The fee invoice tables (EDP-41): the length limits of the number, year and period, the unique keys that stop a student
/// being billed twice for a period and an invoice number being reused, the installment order, and the lines as an owned
/// collection of the invoice. The tenant isolation and the use cases are covered by the functional tests.
/// </summary>
public class FeeInvoiceConfigurationTests
{
    [Test]
    public void ShouldLimitTheNumberYearAndBillingPeriodAsTheDomainDoes()
    {
        var entity = MapInvoice();

        entity.FindProperty(nameof(FeeInvoice.Number))!.GetMaxLength().ShouldBe(FeeInvoice.NumberMaxLength);
        entity.FindProperty(nameof(FeeInvoice.AcademicYear))!.GetMaxLength().ShouldBe(FeeInvoice.AcademicYearMaxLength);
        entity.FindProperty(nameof(FeeInvoice.BillingPeriod))!.GetMaxLength().ShouldBe(FeeInvoice.BillingPeriodLength);
    }

    [Test]
    public void ShouldLimitTheVoidReasonAsTheDomainDoes()
    {
        var entity = MapInvoice();

        entity.FindProperty(nameof(FeeInvoice.VoidReason))!.GetMaxLength().ShouldBe(FeeInvoice.VoidReasonMaxLength);
    }

    [Test]
    public void ShouldKeepInvoiceNumbersUniquePerSchool()
    {
        var entity = MapInvoice();

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(FeeInvoice.SchoolId), nameof(FeeInvoice.Number) }));
    }

    [Test]
    public void ShouldBillAStudentOnlyOncePerPeriodPerSchool()
    {
        var entity = MapInvoice();

        entity.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[]
        {
            nameof(FeeInvoice.SchoolId),
            nameof(FeeInvoice.StudentUserDetailsId),
            nameof(FeeInvoice.AcademicYear),
            nameof(FeeInvoice.BillingPeriod),
        }));
    }

    [Test]
    public void ShouldOwnTheLinesAndDeleteThemWithTheInvoice()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new FeeInvoiceConfiguration());
        builder.ApplyConfiguration(new FeeInvoiceLineConfiguration());
        var lines = builder.Model.FindEntityType(typeof(FeeInvoiceLine))!;

        lines.GetForeignKeys().ShouldContain(fk => fk.DeleteBehavior == DeleteBehavior.Cascade && fk.PrincipalEntityType.ClrType == typeof(FeeInvoice));
    }

    [Test]
    public void ShouldNumberEachInstallmentOncePerInvoice()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new FeeInstallmentConfiguration());
        var installments = builder.Model.FindEntityType(typeof(FeeInstallment))!;

        installments.GetIndexes().ShouldContain(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(FeeInstallment.InvoiceId), nameof(FeeInstallment.Sequence) }));
    }

    private static IMutableEntityType MapInvoice()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new FeeInvoiceConfiguration());
        return builder.Model.FindEntityType(typeof(FeeInvoice))!;
    }
}
