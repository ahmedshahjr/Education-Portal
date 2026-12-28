using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Queries.GetLibraryBook;

/// <summary>
/// One title of the library (EDP-67): its physical copies with their status and, for an issued copy, the current holder and due
/// date; and the circulation history of the title, newest first. The history is the loan rows, which are never deleted, capped at
/// <see cref="GetLibraryBookQueryHandler.HistoryLimit"/> entries (<see cref="LibraryBookDetailDto.HistoryTruncated"/> says so).
/// The title is looked up through the query filters, so another school's title is not found, and the user must view its campus.
/// Needs the Library module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.View)]
public record GetLibraryBookQuery
{
    /// <summary>The title's public id.</summary>
    public Guid BookId { get; init; }
}

/// <summary>One physical copy. <see cref="HolderName"/>, <see cref="HolderType"/> and <see cref="DueDate"/> are set only while it is issued.</summary>
public sealed record LibraryCopyDto(
    Guid Id,
    string Barcode,
    LibraryCopyStatus Status,
    string? HolderName,
    LibraryBorrowerType? HolderType,
    DateOnly? DueDate,
    string? WriteOffReason);

/// <summary>One loan of a copy in the circulation history. An open loan has no <see cref="ReturnDate"/>.</summary>
public sealed record LibraryCirculationEntryDto(
    Guid Id,
    string Barcode,
    string BorrowerName,
    LibraryBorrowerType BorrowerType,
    DateOnly IssueDate,
    DateOnly DueDate,
    DateOnly? ReturnDate,
    decimal FineAmount,
    DateOnly? LostOn);

/// <summary>The title with its copies and its circulation history.</summary>
public sealed record LibraryBookDetailDto(
    Guid Id,
    Guid CampusId,
    string? Isbn,
    string Title,
    string Author,
    string Category,
    string? ShelfLocation,
    decimal ReplacementCost,
    IReadOnlyList<LibraryCopyDto> Copies,
    IReadOnlyList<LibraryCirculationEntryDto> History,
    bool HistoryTruncated,
    string? CurrencyCode,
    int CurrencyDecimals);

public class GetLibraryBookQueryValidator : AbstractValidator<GetLibraryBookQuery>
{
    public GetLibraryBookQueryValidator()
    {
        RuleFor(q => q.BookId).NotEqual(Guid.Empty);
    }
}

public class GetLibraryBookQueryHandler
{
    /// <summary>The most recent loans shown in the history.</summary>
    public const int HistoryLimit = 100;

    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;

    public GetLibraryBookQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
    }

    public async Task<LibraryBookDetailDto> Handle(GetLibraryBookQuery request, CancellationToken cancellationToken)
    {
        var bookId = await _context.LibraryBooks.ResolveIdAsync(request.BookId, cancellationToken);

        var book = await (
            from b in _context.LibraryBooks.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on b.CampusId equals campus.Id
            where b.Id == bookId
            select new { b.CampusId, CampusPublicId = campus.PublicId, b.Isbn, b.Title, b.Author, b.Category, b.ShelfLocation, b.ReplacementCost }).SingleAsync(cancellationToken);

        await _campusAccess.EnsureCampusAsync(book.CampusId, ModuleCode.Library, AccessRight.View, cancellationToken);

        var currency = await SchoolCurrency.FindAsync(_context, _tenant.SchoolId, cancellationToken);

        var copies = await _context.LibraryBookCopies.AsNoTracking()
            .Where(c => c.LibraryBookId == bookId)
            .OrderBy(c => c.Barcode)
            .Select(c => new { c.Id, c.Barcode, c.Status, c.WriteOffReason, c.PublicId })
            .ToListAsync(cancellationToken);

        var openLoans = await (
            from loan in _context.LibraryLoans.AsNoTracking()
            join copy in _context.LibraryBookCopies.AsNoTracking() on loan.CopyId equals copy.Id
            join borrower in _context.UserDetails.AsNoTracking() on loan.BorrowerUserDetailsId equals borrower.Id
            where copy.LibraryBookId == bookId && loan.ReturnDate == null
            select new { copy.Id, borrower.FirstName, borrower.LastName, loan.BorrowerType, loan.DueDate }).ToListAsync(cancellationToken);

        var history = await (
            from loan in _context.LibraryLoans.AsNoTracking()
            join copy in _context.LibraryBookCopies.AsNoTracking() on loan.CopyId equals copy.Id
            join borrower in _context.UserDetails.AsNoTracking() on loan.BorrowerUserDetailsId equals borrower.Id
            where copy.LibraryBookId == bookId
            orderby loan.IssueDate descending, loan.Id descending
            select new
            {
                loan.PublicId,
                copy.Barcode,
                borrower.FirstName,
                borrower.LastName,
                loan.BorrowerType,
                loan.IssueDate,
                loan.DueDate,
                loan.ReturnDate,
                loan.FineAmount,
                loan.LostOn,
            }).Take(HistoryLimit + 1).ToListAsync(cancellationToken);

        var holders = openLoans.ToDictionary(l => l.Id);

        return new LibraryBookDetailDto(
            request.BookId,
            book.CampusPublicId,
            book.Isbn,
            book.Title,
            book.Author,
            book.Category,
            book.ShelfLocation,
            book.ReplacementCost,
            copies.Select(c =>
            {
                var holder = holders.GetValueOrDefault(c.Id);
                return new LibraryCopyDto(
                    c.PublicId,
                    c.Barcode,
                    c.Status,
                    holder is null ? null : holder.FirstName + " " + holder.LastName,
                    holder?.BorrowerType,
                    holder?.DueDate,
                    c.WriteOffReason);
            }).ToList(),
            history.Take(HistoryLimit).Select(h => new LibraryCirculationEntryDto(h.PublicId, h.Barcode, h.FirstName + " " + h.LastName, h.BorrowerType, h.IssueDate, h.DueDate, h.ReturnDate, h.FineAmount, h.LostOn)).ToList(),
            history.Count > HistoryLimit,
            currency.CurrencyCode,
            currency.CurrencyDecimals);
    }
}
