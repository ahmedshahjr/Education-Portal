using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Queries.GetLibraryCatalog;

/// <summary>
/// The library of the school on the campuses the user may view (EDP-67): the titles with their copies, and the open loans with
/// their due date, overdue days and the fine accrued so far. Optional campus filter. Needs the Library module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.View)]
public record GetLibraryCatalogQuery
{
    /// <summary>Only the catalogue of this campus (campus public id). Refused when the user may not view it.</summary>
    public Guid? CampusId { get; init; }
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
    decimal AccruedFine);

/// <summary>The catalogue and the open loans of the school.</summary>
public sealed record LibraryCatalogDto(IReadOnlyList<LibraryBookDto> Books, IReadOnlyList<LibraryLoanDto> OpenLoans);

public class GetLibraryCatalogQueryValidator : AbstractValidator<GetLibraryCatalogQuery>
{
    public GetLibraryCatalogQueryValidator()
    {
        RuleFor(q => q.CampusId).NotEqual(Guid.Empty).When(q => q.CampusId is not null);
    }
}

public class GetLibraryCatalogQueryHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly TimeProvider _timeProvider;

    public GetLibraryCatalogQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _timeProvider = timeProvider;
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

        var books = await (
            from book in _context.LibraryBooks.AsNoTracking()
            join campus in _context.Campuses.AsNoTracking() on book.CampusId equals campus.Id
            where allowed == null || allowed.Contains(book.CampusId)
            where requestedCampusId == null || book.CampusId == requestedCampusId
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

        return new LibraryCatalogDto(
            books.Select(b => new LibraryBookDto(b.PublicId, b.CampusId, b.Isbn, b.Title, b.Author, b.Category, b.ShelfLocation, b.Copies, b.AvailableCopies)).ToList(),
            loans.Select(l =>
            {
                var overdue = Math.Max(0, today.DayNumber - l.DueDate.DayNumber);
                return new LibraryLoanDto(l.PublicId, l.CampusId, l.Barcode, l.Title, l.FirstName + " " + l.LastName, l.BorrowerType, l.IssueDate, l.DueDate, overdue, LibraryRules.FineFor(l.DueDate, today, rules.DailyFine, rules.FineCap));
            }).ToList());
    }
}
