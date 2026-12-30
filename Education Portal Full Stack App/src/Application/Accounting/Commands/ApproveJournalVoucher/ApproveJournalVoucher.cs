using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.ApproveJournalVoucher;

/// <summary>
/// A second person's sign-off on a posted voucher (EDP-90). The books do not change. The person who posted the voucher
/// cannot approve it (segregation of duties). Needs the Approve right on the voucher's campus.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Approve)]
public record ApproveJournalVoucherCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid VoucherId { get; init; }
}

public class ApproveJournalVoucherCommandValidator : AbstractValidator<ApproveJournalVoucherCommand>
{
    public ApproveJournalVoucherCommandValidator()
    {
        RuleFor(c => c.VoucherId).NotEmpty();
    }
}

public class ApproveJournalVoucherCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly IUser _user;
    private readonly TimeProvider _timeProvider;

    public ApproveJournalVoucherCommandHandler(
        IApplicationDbContext context,
        ICampusAccess campusAccess,
        ICurrentTenant tenant,
        IUser user,
        TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _user = user;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ApproveJournalVoucherCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var entry = await _context.JournalEntries
            .FirstOrDefaultAsync(e => e.SchoolId == schoolId && e.PublicId == request.VoucherId, cancellationToken);
        Guard.Against.NotFound(request.VoucherId, entry);

        await _campusAccess.EnsureCampusAsync(entry.CampusId, ModuleCode.Accounting, AccessRight.Approve, cancellationToken);

        var approver = _user.Id ?? throw new ForbiddenAccessException();
        if (approver == entry.CreatedBy)
        {
            throw new ForbiddenAccessException();
        }

        if (entry.Status != JournalStatus.Posted)
        {
            throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalReversedNotApprovable);
        }

        if (entry.ApprovedAt is not null)
        {
            throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalAlreadyApproved);
        }

        entry.Approve(approver, _timeProvider.GetUtcNow());
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw CalendarRules.Invalid("VoucherId", ValidationMessages.JournalVoucherChanged);
        }
    }
}
