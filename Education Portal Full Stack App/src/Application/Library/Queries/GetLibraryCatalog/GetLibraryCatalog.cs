using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Queries.GetLibraryCatalog;

/// <summary>
/// The library of the school on the campuses the user may view (EDP-67): the titles with their copies, and the open loans with
/// their due date, overdue days and the fine accrued so far. Every filter is optional and applied on the server: the campus, a
/// search text (ISBN, title, copy barcode or borrower name), the category, the copy status (titles with a copy in that status;
/// loans only for Issued) and overdue loans only. Needs the Library module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.View)]
public record GetLibraryCatalogQuery
{
    /// <summary>Only the catalogue of this campus (campus public id). Refused when the user may not view it.</summary>
    public Guid? CampusId { get; init; }

    /// <summary>Text to find in an ISBN, a title, a copy barcode or an open loan's borrower name. Blank means no search.</summary>
    public string? Search { get; init; }

    /// <summary>Only titles, and loans of titles, in this category (exact name as listed in <see cref="LibraryCatalogDto.Categories"/>).</summary>
    public string? Category { get; init; }

    /// <summary>Only titles with at least one copy in this status. Loans are shown only for <see cref="LibraryCopyStatus.Issued"/>.</summary>
    public LibraryCopyStatus? CopyStatus { get; init; }

    /// <summary>When true, only open loans past their due date.</summary>
    public bool OverdueOnly { get; init; }
}

/// <summary>A title with its copy counts.</summary>
public sealed record LibraryBookDto(Guid Id, Guid CampusId, string? Isbn, string Title, string Author, string Category, string? ShelfLocation, int Copies, int AvailableCopies);

/// <summary>One copy on loan, with the borrower's name and the fine accrued so far.</summary>
public sealed record LibraryLoanDto(
    Guid Id,
    Guid CampusId,
    string Barcode,
    string Title,
    string BorrowerName,
    LibraryBorrowerType BorrowerType,
    DateOnly IssueDate,
    DateOnly DueDate,
    int OverdueDays,
    decimal AccruedFine,
    LibraryLoanStatus Status);

/// <summary>The catalogue and the open loans of the school. <see cref="Categories"/> lists every category of the campuses the user may view, unfiltered, for the category filter.</summary>
/// <remarks>The fines and replacement costs are in the school's currency (<see cref="CurrencyCode"/>, shown with <see cref="CurrencyDecimals"/> decimals).</remarks>
public sealed record LibraryCatalogDto(IReadOnlyList<LibraryBookDto> Books, IReadOnlyList<LibraryLoanDto> OpenLoans, IReadOnlyList<string> Categories, string? CurrencyCode, int CurrencyDecimals);

/// <summary>Search and category text limits, the same as the Angular filter form.</summary>
public static class LibraryCatalogFilters
{
    public const int SearchMaxLength = 100;
    public const int CategoryMaxLength = 50;
}

public class GetLibraryCatalogQueryValidator : AbstractValidator<GetLibraryCatalogQuery>
{
    public GetLibraryCatalogQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
        RuleFor(q => q.Search).MaximumLength(LibraryCatalogFilters.SearchMaxLength).When(q => q.Search is not null);
        RuleFor(q => q.Category).MaximumLength(LibraryCatalogFilters.CategoryMaxLength).When(q => q.Category is not null);
        RuleFor(q => q.CopyStatus).IsInEnum().When(q => q.CopyStatus is not null);
    }
}

public class GetLibraryCatalogQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;
    private readonly ICurrentTenant _tenant;

    public GetLibraryCatalogQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider, ICurrentTenant tenant)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
        _tenant = tenant;
    }

    public async Task<LibraryCatalogDto> Handle(GetLibraryCatalogQuery request, CancellationToken cancellationToken)
    {
        var allowed = await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Library, AccessRight.View, cancellationToken);

        int? requestedCampusId = null;
        if (request.CampusId is { } campusPublicId)
        {
            var campusId = await _context.Campuses.ResolveIdAsync(campusPublicId, cancellationToken);
            await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.View, cancellationToken);
            requestedCampusId = campusId;
        }

        // The search is matched in lower case; a blank search or category means no filter.
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim().ToLower();
        var category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
        var copyStatus = request.CopyStatus;
        var overdueOnly = request.OverdueOnly;

        var books = await (
            from book in _context.LibraryBooks.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on book.CampusId equals campus.Id
            where allowed == null || allowed.Contains(book.CampusId)
            where requestedCampusId == null || book.CampusId == requestedCampusId
            where category == null || book.Category == category
            where copyStatus == null || _context.LibraryBookCopies.Any(c => c.LibraryBookId == book.Id && c.Status == copyStatus)
            where search == null
                || (book.Isbn != null && book.Isbn.ToLower().Contains(search))
                || book.Title.ToLower().Contains(search)
                || _context.LibraryBookCopies.Any(c => c.LibraryBookId == book.Id && c.Barcode.ToLower().Contains(search))
                || _context.LibraryLoans.Any(l => l.ReturnDate == null
                    && _context.LibraryBookCopies.Any(c => c.Id == l.CopyId && c.LibraryBookId == book.Id)
                    && _context.UserDetails.Any(u => u.Id == l.BorrowerUserDetailsId && (u.FirstName + " " + u.LastName).ToLower().Contains(search)))
            orderby book.Title
            select new
            {
                book.PublicId,
                CampusId = campus.PublicId,
                book.Isbn,
                book.Title,
                book.Author,
                book.Category,
                book.ShelfLocation,
                Copies = _context.LibraryBookCopies.Count(c => c.LibraryBookId == book.Id),
                AvailableCopies = _context.LibraryBookCopies.Count(c => c.LibraryBookId == book.Id && c.Status == LibraryCopyStatus.Available),
            }).ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var rules = await _context.LibrarySettings.AsNoTracking().Select(s => new { s.DailyFine, s.FineCap }).FirstOrDefaultAsync(cancellationToken)
            ?? new { DailyFine = LibraryRules.DailyFine, FineCap = LibraryRules.FineCap };
        var loans = await (
            from loan in _context.LibraryLoans.AsNoTracking()
            join copy in _context.LibraryBookCopies.AsNoTracking() on loan.CopyId equals copy.Id
            join book in _context.LibraryBooks.AsNoTracking() on copy.LibraryBookId equals book.Id
            join borrower in _context.UserDetails.AsNoTracking() on loan.BorrowerUserDetailsId equals borrower.Id
            join campus in _context.Campuses.AsNoTracking() on loan.CampusId equals campus.Id
            where loan.ReturnDate == null
            where allowed == null || allowed.Contains(loan.CampusId)
            where requestedCampusId == null || loan.CampusId == requestedCampusId
            where category == null || book.Category == category
            where copyStatus == null || copyStatus == LibraryCopyStatus.Issued
            where !overdueOnly || loan.DueDate < today
            where search == null
                || copy.Barcode.ToLower().Contains(search)
                || book.Title.ToLower().Contains(search)
                || (book.Isbn != null && book.Isbn.ToLower().Contains(search))
                || (borrower.FirstName + " " + borrower.LastName).ToLower().Contains(search)
            orderby loan.DueDate
            select new
            {
                loan.PublicId,
                CampusId = campus.PublicId,
                copy.Barcode,
                book.Title,
                borrower.FirstName,
                borrower.LastName,
                loan.BorrowerType,
                loan.IssueDate,
                loan.DueDate,
            }).ToListAsync(cancellationToken);

        var categories = await _context.LibraryBooks.AsNoTracking()
            .Where(book => allowed == null || allowed.Contains(book.CampusId))
            .Where(book => requestedCampusId == null || book.CampusId == requestedCampusId)
            .Select(book => book.Category)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        var currency = await SchoolCurrency.FindAsync(_context, _tenant.SchoolId, cancellationToken);

        return new LibraryCatalogDto(
            books.Select(b => new LibraryBookDto(b.PublicId, b.CampusId, b.Isbn, b.Title, b.Author, b.Category, b.ShelfLocation, b.Copies, b.AvailableCopies)).ToList(),
            loans.Select(l =>
            {
                var overdue = Math.Max(0, today.DayNumber - l.DueDate.DayNumber);
                var status = today > l.DueDate ? LibraryLoanStatus.Overdue : LibraryLoanStatus.Issued;
                return new LibraryLoanDto(l.PublicId, l.CampusId, l.Barcode, l.Title, l.FirstName + " " + l.LastName, l.BorrowerType, l.IssueDate, l.DueDate, overdue, LibraryRules.FineFor(l.DueDate, today, rules.DailyFine, rules.FineCap), status);
            }).ToList(),
            categories,
            currency.CurrencyCode,
            currency.CurrencyDecimals);
    }
}
