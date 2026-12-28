namespace EducationPortal.Domain.Enums;

/// <summary>Whether a concession's value is a percentage of the fee or an amount (EDP-40). Never change or reuse a number.</summary>
public enum FeeDiscountType
{
    Percent = 1,
    Amount = 2,
}
