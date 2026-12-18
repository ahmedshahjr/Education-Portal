using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Commands.UpdateFeeHead;

/// <summary>
/// Changes a fee head's name and tax classification, or deactivates it (EDP-39). The code never changes, and a fee head is
/// never deleted. Needs the Fees module with the Edit right.
/// </summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.Edit)]
public record UpdateFeeHeadCommand
{
    public Guid FeeHeadId { get; init; }

    public string Name { get; init; } = string.Empty;

    public FeeTaxClassification TaxClassification { get; init; }

    public bool IsActive { get; init; } = true;
}

public class UpdateFeeHeadCommandValidator : AbstractValidator<UpdateFeeHeadCommand>
{
    public UpdateFeeHeadCommandValidator()
    {
        RuleFor(c => c.FeeHeadId).NotEqual(Guid.Empty);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(FeeHead.NameMaxLength);
        RuleFor(c => c.TaxClassification).IsInEnum();
    }
}

public class UpdateFeeHeadCommandHandler
{
    private readonly IApplicationDbContext _context;

    public UpdateFeeHeadCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task Handle(UpdateFeeHeadCommand request, CancellationToken cancellationToken)
    {
        var id = await _context.FeeHeads.ResolveIdAsync(request.FeeHeadId, cancellationToken);
        var feeHead = await _context.FeeHeads.SingleAsync(f => f.Id == id, cancellationToken);

        feeHead.Change(request.Name, request.TaxClassification);
        feeHead.SetActive(request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
