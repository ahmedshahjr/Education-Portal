using System.Globalization;
using Ardalis.GuardClauses;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.RemoveLibraryBook;

/// <summary>
/// Removes a title and its copies, for a title entered by mistake (EDP-67). A title with any loan is kept for its history. Needs
/// the Library module and the Delete right on the title's campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Delete)]
public record RemoveLibraryBookCommand
{
    public Guid BookId { get; init; }
}

public class RemoveLibraryBookCommandValidator : AbstractValidator<RemoveLibraryBookCommand>
{
    public RemoveLibraryBookCommandValidator()
    {
        RuleFor(c => c.BookId).NotEmpty();
    }
}

public class RemoveLibraryBookCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    public RemoveLibraryBookCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task Handle(RemoveLibraryBookCommand request, CancellationToken cancellationToken)
    {
        var book = await _context.LibraryBooks.FirstOrDefaultAsync(b => b.PublicId == request.BookId, cancellationToken);
        Guard.Against.NotFound(request.BookId, book);
        await _campusAccess.EnsureCampusAsync(book.CampusId, ModuleCode.Library, AccessRight.Delete, cancellationToken);

        var copies = await _context.LibraryBookCopies.Where(c => c.LibraryBookId == book.Id).ToListAsync(cancellationToken);
        var copyIds = copies.Select(c => c.Id).ToList();
        if (await _context.LibraryLoans.AnyAsync(l => copyIds.Contains(l.CopyId), cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.BookId), ValidationMessages.LibraryHasLoanHistory)]);
        }

        _context.LibraryBookCopies.RemoveRange(copies);
        _context.LibraryBooks.Remove(book);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryBook),
            targetId: book.Id.ToString(CultureInfo.InvariantCulture));
    }
}
