using System.Globalization;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Library.Commands.RemoveLibraryCopy;

/// <summary>
/// Removes a copy entered by mistake (EDP-67). A copy that was ever lent is kept for its history and is written off instead. Needs
/// the Library module and the Delete right on the campus. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.Library, Right = AccessRight.Delete)]
public record RemoveLibraryCopyCommand
{
    public Guid CampusId { get; init; }

    public string Barcode { get; init; } = string.Empty;
}

public class RemoveLibraryCopyCommandValidator : AbstractValidator<RemoveLibraryCopyCommand>
{
    public RemoveLibraryCopyCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Barcode).NotEmpty().MaximumLength(LibraryBookCopy.BarcodeMaxLength).WithMessage(_ => ValidationMessages.LibraryFieldInvalid);
    }
}

public class RemoveLibraryCopyCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ISecurityAuditLog _auditLog;

    public RemoveLibraryCopyCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ISecurityAuditLog auditLog)
    {
        _context = context;
        _campusAccess = campusAccess;
        _auditLog = auditLog;
    }

    public async Task Handle(RemoveLibraryCopyCommand request, CancellationToken cancellationToken)
    {
        var campusId = await _context.Campuses.ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.Library, AccessRight.Delete, cancellationToken);

        var barcode = request.Barcode.Trim();
        var copy = await _context.LibraryBookCopies.FirstOrDefaultAsync(c => c.CampusId == campusId && c.Barcode == barcode, cancellationToken)
            ?? throw new NotFoundException(barcode, nameof(LibraryBookCopy));
        if (await _context.LibraryLoans.AnyAsync(l => l.CopyId == copy.Id, cancellationToken))
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Barcode), ValidationMessages.LibraryHasLoanHistory)]);
        }

        _context.LibraryBookCopies.Remove(copy);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.LibraryChanged,
            SecurityAuditOutcome.Success,
            targetType: nameof(LibraryBookCopy),
            targetId: copy.Id.ToString(CultureInfo.InvariantCulture));
    }
}
