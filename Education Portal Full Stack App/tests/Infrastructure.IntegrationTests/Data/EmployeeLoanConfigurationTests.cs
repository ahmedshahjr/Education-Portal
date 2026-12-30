using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The employee loan tables (EDP-58): the database rules that back the domain rules, namely a positive principal, an
/// instalment count of 1 to 120, a positive instalment, one open loan per staff member and one instalment per number. The
/// use cases and the tenant isolation are covered by the functional tests.
/// </summary>
public class EmployeeLoanConfigurationTests
{
    [Test]
    public void ShouldAllowOneSettlementPerLoanWithAPositiveAmount()
    {
        var builder = new ModelBuilder();
        new EmployeeLoanAdjustmentConfiguration().Configure(builder.Entity<EmployeeLoanAdjustment>());
        var entity = builder.Model.FindEntityType(typeof(EmployeeLoanAdjustment))!;

        entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EmployeeLoanAdjustment.LoanId) })).IsUnique.ShouldBeTrue();
        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EmployeeLoanAdjustments_AmountPositive");
        entity.FindProperty(nameof(EmployeeLoanAdjustment.Note))!.GetMaxLength().ShouldBe(EmployeeLoanAdjustment.NoteMaxLength);
    }

    [Test]
    public void ShouldKeepThePrincipalToTheCurrencyPrecisionTheDomainUses()
    {
        var entity = MapLoan();

        var principal = entity.FindProperty(nameof(EmployeeLoan.Principal))!;
        principal.GetPrecision().ShouldBe(18);
        principal.GetScale().ShouldBe(4);
        principal.IsNullable.ShouldBeFalse();
    }

    [Test]
    public void ShouldLimitTheReasonToItsDomainLength()
    {
        var entity = MapLoan();

        entity.FindProperty(nameof(EmployeeLoan.Reason))!.GetMaxLength().ShouldBe(EmployeeLoan.ReasonMaxLength);
    }

    [Test]
    public void ShouldRejectANonPositivePrincipalAndAnInstalmentCountOutsideOneToOneHundredTwenty()
    {
        var entity = MapLoan();

        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EmployeeLoans_PrincipalPositive");
        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EmployeeLoans_InstallmentCount");
    }

    [Test]
    public void ShouldAllowOnlyOneOpenLoanPerStaffMemberInTheDatabase()
    {
        var entity = MapLoan();

        var index = entity.GetIndexes().Single(i => i.GetDatabaseName() == "IX_EmployeeLoans_OneOpenPerStaff");
        index.IsUnique.ShouldBeTrue();
        index.Properties.Select(p => p.Name).ShouldBe(new[] { nameof(EmployeeLoan.UserDetailsId) });
        index.GetFilter().ShouldBe("\"Status\" IN (1, 2)");
    }

    [Test]
    public void ShouldReadTheInstalmentsThroughTheBackingFieldOnly()
    {
        var entity = MapLoan();

        entity.FindProperty("Installments").ShouldBeNull();
        var navigation = entity.FindNavigation("_installments")!;
        navigation.IsCollection.ShouldBeTrue();
        navigation.PropertyInfo.ShouldBeNull();
        navigation.GetPropertyAccessMode().ShouldBe(PropertyAccessMode.Field);
    }

    [Test]
    public void ShouldRejectANonPositiveInstalmentInTheDatabase()
    {
        var entity = MapInstalment();

        entity.GetCheckConstraints().ShouldContain(c => c.Name == "CK_EmployeeLoanInstallments_AmountPositive");
    }

    [Test]
    public void ShouldNumberEachInstalmentOncePerLoan()
    {
        var entity = MapInstalment();

        var index = entity.GetIndexes().Single(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EmployeeLoanInstallment.LoanId), nameof(EmployeeLoanInstallment.Number) }));
        index.IsUnique.ShouldBeTrue();
    }

    [Test]
    public void ShouldDeleteTheInstalmentsWithTheirLoan()
    {
        var entity = MapInstalment();

        var loanKey = entity.GetForeignKeys().Single(fk => fk.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EmployeeLoanInstallment.LoanId) }));
        loanKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }

    private static IMutableEntityType MapLoan()
    {
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new EmployeeLoanConfiguration());
        return builder.Model.FindEntityType(typeof(EmployeeLoan))!;
    }

    private static IMutableEntityType MapInstalment()
    {
        // The loan configuration declares the instalments' foreign key, so both are needed.
        var builder = new ModelBuilder();
        builder.ApplyConfiguration(new EmployeeLoanConfiguration());
        builder.ApplyConfiguration(new EmployeeLoanInstallmentConfiguration());
        return builder.Model.FindEntityType(typeof(EmployeeLoanInstallment))!;
    }
}
