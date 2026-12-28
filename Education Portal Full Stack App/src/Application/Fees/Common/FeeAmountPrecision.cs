using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using FluentValidation.Results;

namespace EducationPortal.Application.Fees.Common;

/// <summary>Refuses an amount with more decimals than the school's currency has (EDP-39): it could never be paid exactly.</summary>
public static class FeeAmountPrecision
{
    public static void Ensure(Country currency, params (string Field, decimal Amount)[] amounts)
    {
        var failures = amounts
            .Where(a => decimal.Round(a.Amount, currency.CurrencyDecimals) != a.Amount)
            .Select(a => new ValidationFailure(a.Field, ValidationMessages.FeeAmountDecimals))
            .ToList();
        if (failures.Count > 0)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException(failures);
        }
    }
}
