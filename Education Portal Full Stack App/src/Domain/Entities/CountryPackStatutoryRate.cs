using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// One statutory payroll deduction of a country pack, as a percentage of basic pay (EDP-59, the table
/// <c>CountryPackStatutoryRates</c>). Platform reference data: no <c>SchoolId</c>, and only the master tenant sets it. A pack
/// with no rate configured deducts nothing, so rates are never invented in code; the maintainer enters each one from its
/// official source.
/// </summary>
public class CountryPackStatutoryRate : BaseEntity
{
    public const int CodeMaxLength = 64;
    public const int NameMaxLength = 100;

    private CountryPackStatutoryRate()
    {
        // For EF Core.
        PackCode = string.Empty;
        Code = string.Empty;
        Name = string.Empty;
    }

    private CountryPackStatutoryRate(string packCode, string code, string name, decimal ratePercent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(code.Length, CodeMaxLength, nameof(code));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, NameMaxLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfNegative(ratePercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ratePercent, 100m, nameof(ratePercent));

        PackCode = packCode.Trim().ToUpperInvariant();
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        RatePercent = ratePercent;
        IsActive = true;
    }

    /// <summary>Creates a rate. Only the master tenant's seeding or provisioning calls this.</summary>
    public static CountryPackStatutoryRate Create(string packCode, string code, string name, decimal ratePercent) =>
        new(packCode, code, name, ratePercent);

    /// <summary>The pack the rate belongs to, such as <c>AE</c>.</summary>
    public string PackCode { get; private set; }

    /// <summary>The deduction's code within its pack, such as <c>EMPLOYEE_PENSION</c>.</summary>
    public string Code { get; private set; }

    public string Name { get; private set; }

    /// <summary>The deduction as a percentage of basic pay, from 0 to 100.</summary>
    public decimal RatePercent { get; private set; }

    /// <summary>An inactive rate is not deducted. Rates are switched off, never deleted, so old runs stay explainable.</summary>
    public bool IsActive { get; private set; }

    public void Deactivate()
    {
        IsActive = false;
    }
}
