using System.Globalization;
using System.Text.RegularExpressions;
using EducationPortal.Application.Accounting.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Accounting.Commands.CreateLedgerAccount;

/// <summary>
/// Adds an account to the school's chart (EDP-44). Without a parent it is a tier 1 root; with one it sits one tier below
/// it and takes the parent's type. The number is unique in the school. Needs the Accounting module. Audited by the change
/// audit of commercial records.
/// </summary>
[Authorize(Module = ModuleCode.Accounting, Right = AccessRight.Create)]
public record CreateLedgerAccountCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The parent account's public id, or <c>null</c> for a tier 1 root.</summary>
    public Guid? ParentId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public AccountType Type { get; init; }
}

public class CreateLedgerAccountCommandValidator : AbstractValidator<CreateLedgerAccountCommand>
{
    private static readonly Regex CodePattern = new(
        $"^[0-9]{{{LedgerAccount.CodeMinLength},{LedgerAccount.CodeMaxLength}}}$",
        RegexOptions.CultureInvariant);

    public CreateLedgerAccountCommandValidator()
    {
        RuleFor(c => c.Code)
            .Must(code => CodePattern.IsMatch(code ?? string.Empty))
            .WithMessage(_ => ValidationMessages.AccountCodeFormat);
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(LedgerAccount.NameMaxLength)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(_ => ValidationMessages.TextMustNotBeBlank);
        RuleFor(c => c.Type).IsInEnum();
    }
}

public class CreateLedgerAccountCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateLedgerAccountCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateLedgerAccountCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var parent = await LedgerAccountRules.ResolveParentAsync(_context, schoolId, request.ParentId, cancellationToken);

        var tier = LedgerAccountRules.TierUnder(parent);
        LedgerAccountRules.EnsureSameTypeAsParent(parent, request.Type);
        await LedgerAccountRules.EnsureNoPostingsAsync(_context, parent, cancellationToken);
        await LedgerAccountRules.EnsureCodeFreeAsync(_context, schoolId, request.Code, cancellationToken);

        var account = LedgerAccount.Create(schoolId, parent?.Id, tier, request.Code, request.Name, request.Type, isSystemControl: false);
        _context.LedgerAccounts.Add(account);
        await _context.SaveChangesAsync(cancellationToken);

        return account.PublicId;
    }
}
