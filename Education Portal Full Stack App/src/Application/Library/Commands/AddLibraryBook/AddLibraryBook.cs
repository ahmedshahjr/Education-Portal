using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.AddLibraryBook;

/// <summary>
/// Adds a title to the catalogue of a campus with its physical copies, each found by a barcode (EDP-67). Barcodes are unique per
/// campus. Needs the Library module and the Create right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Create)]
public record AddLibraryBookCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public string? Isbn { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Author { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string? ShelfLocation { get; init; }

    /// <summary>What a lost copy costs, in the campus currency.</summary>
    public decimal ReplacementCost { get; init; }

    /// <summary>The barcodes of the physical copies to add. At least one.</summary>
    public IReadOnlyList<string> Barcodes { get; init; } = [];
}

public class AddLibraryBookCommandValidator : AbstractValidator<AddLibraryBookCommand>
{
    public AddLibraryBookCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(LibraryBook.TitleMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.Author).NotEmpty().MaximumLength(LibraryBook.AuthorMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.Category).NotEmpty().MaximumLength(LibraryBook.CategoryMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
        RuleFor(c => c.Isbn).MaximumLength(LibraryBook.IsbnMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid).When(c => c.Isbn is not null);
        RuleFor(c => c.ShelfLocation).MaximumLength(LibraryBook.ShelfLocationMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid).When(c => c.ShelfLocation is not null);
        RuleFor(c => c.ReplacementCost).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Barcodes).NotEmpty();
        RuleForEach(c => c.Barcodes)
            .NotEmpty()
            .MaximumLength(LibraryBookCopy.BarcodeMaxLength)
            .WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class AddLibraryBookCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;

    public AddLibraryBookCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(AddLibraryBookCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Create, cancellationToken);

        var barcodes = request.Barcodes.Select(b => b.Trim()).ToList();
        if (barcodes.Distinct(StringComparer.Ordinal).Count() != barcodes.Count)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcodes), ValidationMessages.LibraryBarcodeTaken)]);
        }

        var taken = await _context.LibraryBookCopies.AnyAsync(c => c.CampusId == campusId && barcodes.Contains(c.Barcode), cancellationToken);
        if (taken)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcodes), ValidationMessages.LibraryBarcodeTaken)]);
        }

        var book = LibraryBook.Add(schoolId, campusId, request.Isbn, request.Title, request.Author, request.Category, request.ShelfLocation, request.ReplacementCost);
        _context.LibraryBooks.Add(book);
        await _context.SaveChangesAsync(cancellationToken);

        foreach (var barcode in barcodes)
        {
            _context.LibraryBookCopies.Add(LibraryBookCopy.Add(schoolId, campusId, book.Id, barcode));
        }
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryBook),
            targetId: book.Id.ToString(CultureInfo.InvariantCulture));

        return book.PublicId;
    }
}
