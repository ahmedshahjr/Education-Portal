using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.UpdateLedgerAccount;

/// <summary>
/// Changes an account's name or switches it on or off (EDP-44). The number, the type and the parent never change, so
/// a posted journal keeps its meaning. Neither a system control account nor
/// one with a balance can be deactivated. Needs the Accounting module.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Edit)]
public record UpdateLedgerAccountCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The account's public id, taken from the route.</summary>
    public Guid AccountId { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}

public class UpdateLedgerAccountCommandValidator : AbstractValidator<UpdateLedgerAccountCommand>
{
    public UpdateLedgerAccountCommandValidator()
    {
        RuleFor(c => c.AccountId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(LedgerAccount.NameMaxLength)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(_ => ValidationMessages.TextMustNotBeBlank);
    }
}

public class UpdateLedgerAccountCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public UpdateLedgerAccountCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task Handle(UpdateLedgerAccountCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var account = await _context.LedgerAccounts.FirstOrDefaultAsync(a => a.SchoolId == schoolId && a.PublicId == request.AccountId, cancellationToken);
        Guard.Against.NotFound(request.AccountId, account);

        if (!request.IsActive && account.IsSystemControl)
        {
            throw CalendarRules.Invalid("IsActive", ValidationMessages.SystemAccountNotDeactivated);
        }

        if (!request.IsActive && account.IsActive)
        {
            await LedgerAccountRules.EnsureZeroBalanceAsync(_context, account, cancellationToken);
        }

        account.Rename(request.Name);
        account.SetActive(request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
