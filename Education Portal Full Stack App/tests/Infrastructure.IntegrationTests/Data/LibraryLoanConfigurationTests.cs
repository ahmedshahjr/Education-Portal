using EducationPortal.Domain.Entities;
using EducationPortal.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace EducationPortal.Infrastructure.IntegrationTests.Data;

/// <summary>
/// The day a loan was reported lost (EDP-67, the column <c>LostOn</c>). It is a nullable date, so a loan returned normally keeps it empty.
/// The column type comes from the Npgsql model built without connecting, so no database is needed here. The value round-trips through
/// PostgreSQL in the functional tests (ShouldStoreTheDayALostLoanWasReportedAndLeaveItEmptyOtherwise).
/// </summary>
public class LibraryLoanConfigurationTests
{
    [Test]
    public void ShouldMapTheLostDayToANullableDateColumn()
    {
        using var context = new LibraryLoanModelContext();
        var property = context.Model.FindEntityType(typeof(LibraryLoan))!.FindProperty(nameof(LibraryLoan.LostOn))!;

        property.ClrType.ShouldBe(typeof(DateOnly?));
        property.IsNullable.ShouldBeTrue();
        property.GetColumnType().ShouldBe("date");
    }

    private sealed class LibraryLoanModelContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseNpgsql("Host=unused");

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LibraryLoan>().Ignore(l => l.DomainEvents);
            modelBuilder.ApplyConfiguration(new LibraryLoanConfiguration());

            // The foreign keys point at other tables whose own configurations are not needed for the column checked here.
            modelBuilder.Ignore<School>();
            modelBuilder.Ignore<Campus>();
            modelBuilder.Ignore<UserDetails>();
            modelBuilder.Ignore<LibraryBookCopy>();
            modelBuilder.Ignore<FeeInvoice>();
        }
    }
}
