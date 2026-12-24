using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Fees.Common;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Queries.GetFeeHeads;

/// <summary>The school's fee heads, active and inactive, by code (EDP-39). Needs the Fees module with the View right.</summary>
[Authorize(Module = ModuleCode.Fees, Right = AccessRight.View)]
public record GetFeeHeadsQuery;

public class GetFeeHeadsQueryHandler
{
    private readonly IApplicationDbContext _context;

    public GetFeeHeadsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<FeeHeadDto>> Handle(GetFeeHeadsQuery request, CancellationToken cancellationToken)
    {
        return await _context.FeeHeads
            .AsNoTracking()
            .OrderBy(f => f.Code)
            .Select(f => new FeeHeadDto(
                f.PublicId,
                f.Code,
                f.Name,
                f.TaxClassification,
                f.IsActive,
                f.LedgerAccount != null ? f.LedgerAccount.PublicId : null,
                f.LedgerAccount != null ? f.LedgerAccount.Code : null))
            .ToListAsync(cancellationToken);
    }
}
