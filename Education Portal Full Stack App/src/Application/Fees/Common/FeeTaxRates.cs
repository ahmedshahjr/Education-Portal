using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Fees.Common;

/// <summary>
/// The tax rate of each of the school's fee heads (EDP-41): a standard-rated head takes the country's rate, a zero-rated or
/// exempt head takes none. Load it after any fee head that billing creates.
/// </summary>
public sealed class FeeTaxRates
{
    private readonly HashSet<int> _standardRated;
    private readonly decimal _standardRate;

    private FeeTaxRates(HashSet<int> standardRated, decimal standardRate)
    {
        _standardRated = standardRated;
        _standardRate = standardRate;
    }

    public static async Task<FeeTaxRates> LoadAsync(IApplicationDbContext context, decimal standardRate, CancellationToken cancellationToken)
    {
        var heads = await context.FeeHeads.AsNoTracking()
            .Where(h => h.TaxClassification == FeeTaxClassification.StandardRated)
            .Select(h => h.Id)
            .ToListAsync(cancellationToken);

        return new FeeTaxRates(heads.ToHashSet(), standardRate);
    }

    public decimal For(int feeHeadId) => _standardRated.Contains(feeHeadId) ? _standardRate : 0m;
}
