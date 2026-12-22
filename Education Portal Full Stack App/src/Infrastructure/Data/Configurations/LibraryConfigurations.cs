using EducationPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EducationPortal.Infrastructure.Data.Configurations;

public class LibraryBookConfiguration : IEntityTypeConfiguration<LibraryBook>
{
    public void Configure(EntityTypeBuilder<LibraryBook> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(b => b.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(b => b.CampusId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(b => b.Isbn).HasMaxLength(LibraryBook.IsbnMaxLength);
        builder.Property(b => b.Title).IsRequired().HasMaxLength(LibraryBook.TitleMaxLength);
        builder.Property(b => b.Author).IsRequired().HasMaxLength(LibraryBook.AuthorMaxLength);
        builder.Property(b => b.Category).IsRequired().HasMaxLength(LibraryBook.CategoryMaxLength);
        builder.Property(b => b.ShelfLocation).HasMaxLength(LibraryBook.ShelfLocationMaxLength);
        builder.Property(b => b.ReplacementCost).HasPrecision(12, 2);
    }
}

public class LibraryBookCopyConfiguration : IEntityTypeConfiguration<LibraryBookCopy>
{
    public void Configure(EntityTypeBuilder<LibraryBookCopy> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(c => c.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(c => c.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LibraryBook>().WithMany().HasForeignKey(c => c.LibraryBookId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.Barcode).IsRequired().HasMaxLength(LibraryBookCopy.BarcodeMaxLength);
        builder.Property(c => c.WriteOffReason).HasMaxLength(LibraryBookCopy.ReasonMaxLength);

        // The barcode is unique per campus (EDP-67).
        builder.HasIndex(c => new { c.CampusId, c.Barcode }).IsUnique();
    }
}

public class LibraryLoanConfiguration : IEntityTypeConfiguration<LibraryLoan>
{
    public void Configure(EntityTypeBuilder<LibraryLoan> builder)
    {
        builder.HasOne<School>().WithMany().HasForeignKey(l => l.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Campus>().WithMany().HasForeignKey(l => l.CampusId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LibraryBookCopy>().WithMany().HasForeignKey(l => l.CopyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserDetails>().WithMany().HasForeignKey(l => l.BorrowerUserDetailsId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.FeeInvoice).WithMany().HasForeignKey(l => l.FeeInvoiceId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(l => l.FineAmount).HasPrecision(12, 2);

        // The open loans of one borrower and the open loans of one copy are read on every issue and return.
        builder.HasIndex(l => new { l.SchoolId, l.BorrowerUserDetailsId, l.ReturnDate });
        builder.HasIndex(l => new { l.CopyId, l.ReturnDate });
    }
}
