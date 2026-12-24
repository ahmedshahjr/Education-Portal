using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.PostJournalVoucher;

/// <summary>
/// Posts a balanced manual voucher to a campus (EDP-45): at least two lines on active posting accounts, each with a debit or
/// a credit, and debits equal to credits. The campus date must be open for the vouchers section (EDP-6). Needs the
/// Accounting module with the Create right on the campus. A posted voucher is never edited or deleted.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Create)]
public record PostJournalVoucherCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    public Guid CampusId { get; init; }

    public VoucherType Type { get; init; }

    public DateOnly EntryDate { get; init; }

    public string Narration { get; init; } = string.Empty;

    public IReadOnlyList<JournalLineInput> Lines { get; init; } = [];
}

public class PostJournalVoucherCommandValidator : AbstractValidator<PostJournalVoucherCommand>
{
    public PostJournalVoucherCommandValidator()
    {
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.EntryDate).Must(date => date != default).WithMessage(_ => ValidationMessages.DateRequired);
        RuleFor(c => c.Narration).NotEmpty().MaximumLength(JournalEntry.NarrationMaxLength)
            .Must(narration => !string.IsNullOrWhiteSpace(narration)).WithMessage(_ => ValidationMessages.TextMustNotBeBlank);
        RuleFor(c => c.Lines).NotEmpty();
    }
}

public class PostJournalVoucherCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICampusAccess _campusAccess;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _timeProvider;

    public PostJournalVoucherCommandHandler(IApplicationDbContext context, ICampusAccess campusAccess, ICurrentTenant tenant, TimeProvider timeProvider)
    {
        _context = context;
        _campusAccess = campusAccess;
        _tenant = tenant;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(PostJournalVoucherCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);

        var campus = await _context.Campuses.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == request.CampusId, cancellationToken);
        Guard.Against.NotFound(request.CampusId, campus);
        await _campusAccess.EnsureCampusAsync(campus.Id, ModuleCode.Accounting, AccessRight.Create, cancellationToken);
        await DataLockRules.EnsureOpenAsync(_context, _timeProvider, campus.Id, DataLockSection.AccountingVouchers, request.EntryDate, cancellationToken);

        JournalRules.EnsureLinesBalance(request.Lines);
        var accounts = await JournalRules.ResolvePostingAccountsAsync(_context, schoolId, request.Lines, cancellationToken);

        var number = await JournalRules.NextNumberAsync(_context, schoolId, request.Type, request.EntryDate.Year, cancellationToken);
        var entry = JournalEntry.Post(
            schoolId,
            campus.Id,
            request.Type,
            number,
            request.EntryDate,
            request.Narration,
            JournalSource.Manual,
            request.Lines.Select(l => (accounts[l.AccountId].Id, l.Debit, l.Credit)).ToList());

        _context.JournalEntries.Add(entry);
        await _context.SaveChangesAsync(cancellationToken);

        return entry.PublicId;
    }
}
