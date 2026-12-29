namespace EducationPortal.Domain.Entities;

/// <summary>What was in force when an invoice was issued (EDP-41): the tax rate, the country pack and the earlier arrears.</summary>
public sealed record FeeBillingSnapshot(decimal TaxRate, string? CountryPackCode, int? CountryPackVersion, decimal PreviousArrears);
