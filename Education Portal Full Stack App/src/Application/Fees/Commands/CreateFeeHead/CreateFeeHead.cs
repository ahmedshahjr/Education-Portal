using EducationPortal.Application.Common.Exceptions;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.CreateFeeHead;

/// <summary>Adds a fee head (tuition, lab, uniform...) to the school (EDP-39). Needs the Fees module with the Create right.</summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Create)]
public record CreateFeeHeadCommand
{
    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public FeeTaxClassification TaxClassification { get; init; }

    /// <summary>The ledger account the fees post to, or null for none yet.</summary>
    public Guid? LedgerAccountId { get; init; }
}

public class CreateFeeHeadCommandValidator : AbstractValidator<CreateFeeHeadCommand>
{
    public CreateFeeHeadCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(FeeHead.CodeMaxLength);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(FeeHead.NameMaxLength);
        RuleFor(c => c.TaxClassification).IsInEnum();
    }
}

public class CreateFeeHeadCommandHandler
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenant _tenant;

    public CreateFeeHeadCommandHandler(IApplicationDbContext context, ICurrentTenant tenant)
    {
        _context = context;
        _tenant = tenant;
    }

    public async Task<Guid> Handle(CreateFeeHeadCommand request, CancellationToken cancellationToken)
    {
        var feeHead = FeeHead.Create(_tenant.SchoolId, request.Code, request.Name, request.TaxClassification);
        feeHead.LinkLedgerAccount(await FeeHeadLedgerAccount.ResolveAsync(_context, request.LedgerAccountId, cancellationToken));

        var taken = await _context.FeeHeads.AnyAsync(f => f.Code == feeHead.Code, cancellationToken);
        if (taken)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(request.Code), ValidationMessages.FeeHeadCodeTaken)]);
        }

        _context.FeeHeads.Add(feeHead);
        await _context.SaveChangesAsync(cancellationToken);
        return feeHead.PublicId;
    }
}
