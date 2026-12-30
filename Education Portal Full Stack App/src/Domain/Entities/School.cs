using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A tenant. A school is reached on its own domain (AGENTS.md section 2), and the domain is how a request finds its
/// school before anyone signs in. The domain is optional: a school without one signs in on the master tenant's domain, and
/// the server finds its school from the account (the email is unique across the platform). Exactly one school is the
/// master tenant, the platform owner: it is created once by
/// <see cref="CreateMaster"/>, no method can change <see cref="IsMaster"/>, and a unique index allows only one.
/// </summary>
public class School : BaseSoftDeletableEntity
{
    public const int NameMaxLength = 200;
    public const int DomainMaxLength = 253;

    /// <summary>The accent colour a school starts with: the theme's default cyan.</summary>
    public static readonly HexColor DefaultAccentColor = HexColor.From("#00a1ff");

    private readonly List<Campus> _campuses = [];

    private School()
    {
        // For EF Core.
        Name = string.Empty;
        AccentColor = DefaultAccentColor;
    }

    private School(string name, string? domain, bool isMaster)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Trim().Length, NameMaxLength, nameof(name));

        Name = name.Trim();
        Domain = NormalizeOptionalDomain(domain);
        IsMaster = isMaster;

        if (isMaster && Domain is null)
        {
            throw new ArgumentException("The master tenant needs a domain.", nameof(domain));
        }

        AccentColor = DefaultAccentColor;

        // Every school has its registration campus from the start, saved with it in the same save.
        _campuses.Add(Campus.CreateMain());
    }

    /// <summary>
    /// The school's campuses. It always holds exactly one main campus, created with the school; nothing removes it, and
    /// the database allows only one per school.
    /// </summary>
    public IReadOnlyCollection<Campus> Campuses => _campuses;

    /// <summary>Creates the master tenant. Only seeding calls this; there is no use case for it.</summary>
    public static School CreateMaster(string name, string domain) => new(name, domain, isMaster: true);

    /// <summary>Creates a school. A blank <paramref name="domain"/> means it has none and signs in on the master tenant's domain.</summary>
    public static School Create(string name, string? domain) => new(name, domain, isMaster: false);

    /// <summary>The master tenant can never be switched off or deleted: the platform needs one.</summary>
    protected override bool CanBeDeactivated => !IsMaster;

    /// <summary>
    /// The customer (tenant) that owns this school (ADR-021). Zero until <see cref="AssignToTenant"/> sets it; registration and
    /// seeding always set it, and the database requires it once the tenant migration is in place.
    /// </summary>
    public int TenantId { get; private set; }

    /// <summary>Puts the school under a tenant. Only the master domain adds a school to a tenant (AddSchoolToTenant).</summary>
    public void AssignToTenant(int tenantId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tenantId);

        TenantId = tenantId;
    }

    public string Name { get; private set; }

    /// <summary>
    /// The school's own switch for AI tool access (ADR-029), off until an administrator switches it on. On the master tenant it
    /// is the global switch: while it is off, no school has access.
    /// </summary>
    public bool McpEnabled { get; private set; }

    /// <summary>The master tenant's block of one school's AI tool access, whatever the school's own switch says.</summary>
    public bool McpBlocked { get; private set; }

    public void SetMcpEnabled(bool enabled) => McpEnabled = enabled;

    public void SetMcpBlocked(bool blocked)
    {
        if (IsMaster && blocked)
        {
            throw new InvalidOperationException("The master tenant uses the global switch, not a block.");
        }

        McpBlocked = blocked;
    }

    /// <summary>
    /// The host name the school is reached on, in lower case without a port, for example <c>school1.com</c>, or <c>null</c>
    /// when it has none and signs in on the master tenant's domain.
    /// </summary>
    public string? Domain { get; private set; }

    /// <summary>True when the school has its own domain.</summary>
    public bool HasOwnDomain => Domain is not null;

    /// <summary>True for the one master tenant. Set at creation and never changed.</summary>
    public bool IsMaster { get; private set; }

    /// <summary>The accent colour of the school's UI, for example the primary buttons and links.</summary>
    public HexColor AccentColor { get; private set; }

    /// <summary>The background colour of the sidebar, or <c>null</c> for the theme's default.</summary>
    public HexColor? SidebarColor { get; private set; }

    /// <summary>
    /// The country whose languages, time zone and currency the school uses, or <c>null</c> for the platform defaults
    /// (English only, UTC). Only the master tenant assigns it.
    /// </summary>
    public int? CountryId { get; private set; }

    /// <summary>The country pack code the school is bound to (EDP-26), or <c>null</c> until it is bound.</summary>
    public string? CountryPackCode { get; private set; }

    /// <summary>The version of the bound country pack (EDP-26), or <c>null</c> until it is bound.</summary>
    public int? CountryPackVersion { get; private set; }

    /// <summary>Binds the school to a country pack version. Set by the country assignment, never by the client.</summary>
    public void BindCountryPack(string code, int version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentOutOfRangeException.ThrowIfLessThan(version, 1, nameof(version));

        CountryPackCode = code.Trim().ToUpperInvariant();
        CountryPackVersion = version;
    }

    public void AssignCountry(int? countryId)
    {
        if (countryId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(countryId), countryId, "A country id is positive.");
        }

        CountryId = countryId;
    }

    /// <summary>Where the school's data is kept, or <c>null</c> when not set. Only the master tenant sets it.</summary>
    public DataRegion? DataRegion { get; private set; }

    public void AssignDataRegion(DataRegion? dataRegion)
    {
        if (dataRegion is { } region && !Enum.IsDefined(region))
        {
            throw new ArgumentOutOfRangeException(nameof(dataRegion), dataRegion, "Unknown data region.");
        }

        DataRegion = dataRegion;
    }

    /// <summary>
    /// A tax rate in percent for this school's invoices that replaces its country's price-book rate, or <c>null</c> to use
    /// the country's. Only the master tenant sets it.
    /// </summary>
    public decimal? TaxRateOverride { get; private set; }

    public void SetTaxRateOverride(decimal? taxRate)
    {
        if (taxRate is { } rate && !PriceBook.IsValidTaxRate(rate))
        {
            throw new ArgumentOutOfRangeException(nameof(taxRate), taxRate, "A tax rate is a percentage from 0 to 100 with at most two decimal places.");
        }

        TaxRateOverride = taxRate;
    }

    /// <summary>
    /// Changes the school's name and the host name it is reached on, or clears the domain (blank). The master tenant's domain
    /// never changes: the platform is reached on it. Domain uniqueness across schools is checked by the use case, which has
    /// the other schools.
    /// </summary>
    public void UpdateProfile(string name, string? domain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Trim().Length, NameMaxLength, nameof(name));

        var normalizedDomain = NormalizeOptionalDomain(domain);
        if (IsMaster && normalizedDomain != Domain)
        {
            throw new InvalidOperationException("The master tenant's domain cannot be changed.");
        }

        Name = name.Trim();
        Domain = normalizedDomain;
    }

    /// <summary>The longest prefix a school can show before its campus codes.</summary>
    public const int CampusCodePrefixMaxLength = 6;

    /// <summary>Whether campus codes are shown with <see cref="CampusCodePrefix"/> in front of them.</summary>
    public bool CampusCodePrefixEnabled { get; private set; }

    /// <summary>The prefix in upper case (letters and digits), kept even while it is switched off.</summary>
    public string? CampusCodePrefix { get; private set; }

    /// <summary>
    /// Sets whether campus codes show a prefix, and the prefix. When the prefix is on it is required: 1 to 6 letters or digits.
    /// When it is off the code is shown alone; a prefix given with it is kept.
    /// </summary>
    public void ConfigureCampusCodes(bool prefixEnabled, string? prefix)
    {
        var normalized = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim().ToUpperInvariant();

        if (normalized is not null && (normalized.Length > CampusCodePrefixMaxLength || !normalized.All(ch => ch is (>= 'A' and <= 'Z') or (>= '0' and <= '9'))))
        {
            throw new ArgumentException("A campus code prefix is up to 6 letters or digits.", nameof(prefix));
        }

        if (prefixEnabled && normalized is null)
        {
            throw new ArgumentException("A campus code prefix is needed when the prefix is on.", nameof(prefix));
        }

        CampusCodePrefixEnabled = prefixEnabled;
        CampusCodePrefix = normalized;
    }

    /// <summary>What a campus code looks like for this school: the prefix and the code when the prefix is on, the code alone otherwise.</summary>
    public string CampusDisplayCode(string code) =>
        CampusCodePrefixEnabled && CampusCodePrefix is { } prefix ? prefix + code : code;

    public void UpdateBranding(HexColor accentColor, HexColor? sidebarColor)
    {
        ArgumentNullException.ThrowIfNull(accentColor);

        AccentColor = accentColor;
        SidebarColor = sidebarColor;
    }

    /// <summary>The school's name in the local language and script, or <c>null</c>.</summary>
    public string? LocalName { get; private set; }

    public string? RegistrationNumber { get; private set; }

    /// <summary>The body the school is registered with, for example a provincial education board.</summary>
    public string? RegistrationAuthority { get; private set; }

    public string? TaxNumber { get; private set; }

    public string? Address { get; private set; }

    /// <summary>The city of the school's head office, from the location data of its country.</summary>
    public int? CityId { get; private set; }

    public City? City { get; private set; }

    public string? Phone { get; private set; }

    public string? Email { get; private set; }

    public string? Website { get; private set; }

    /// <summary>The month (1 to 12) the school's academic year usually starts in.</summary>
    public int AcademicYearStartMonth { get; private set; } = SchoolDetails.DefaultAcademicYearStartMonth;

    /// <summary>
    /// Replaces the school's registration and contact details. The values were checked by <see cref="SchoolDetails.Create"/>;
    /// the use case has checked the city is in the school's country.
    /// </summary>
    public void UpdateDetails(SchoolDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted school cannot be changed.");
        }

        LocalName = details.LocalName;
        RegistrationNumber = details.RegistrationNumber;
        RegistrationAuthority = details.RegistrationAuthority;
        TaxNumber = details.TaxNumber;
        Address = details.Address;
        CityId = details.CityId;
        Phone = details.Phone;
        Email = details.Email;
        Website = details.Website;
        AcademicYearStartMonth = details.AcademicYearStartMonth;
    }

    /// <summary>Like <see cref="NormalizeDomain"/>, but a blank domain is <c>null</c>: the school has none.</summary>
    public static string? NormalizeOptionalDomain(string? domain) =>
        string.IsNullOrWhiteSpace(domain) ? null : NormalizeDomain(domain);

    /// <summary>
    /// Lower-cases a host name and removes a trailing dot. Throws when it is not a plain host name (letters, digits,
    /// dots and hyphens), so a port, path or scheme can never be stored as a domain.
    /// </summary>
    public static string NormalizeDomain(string domain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        var normalized = domain.Trim().TrimEnd('.').ToLowerInvariant();

        if (!IsValidDomain(normalized))
        {
            throw new ArgumentException("A domain must be a host name such as school1.com.", nameof(domain));
        }

        return normalized;
    }

    /// <summary>True when the lower-case domain is a valid host name (used by request validation too).</summary>
    public static bool IsValidDomain(string domain) =>
        domain.Length is > 0 and <= DomainMaxLength
        && domain.Split('.').All(label =>
            label.Length is > 0 and <= 63
            && !label.StartsWith('-')
            && !label.EndsWith('-')
            && label.All(ch => ch is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'));
}
