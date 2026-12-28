namespace EducationPortal.Domain.Entities;

/// <summary>
/// A versioned regional configuration (EDP-26, Phase 1). Platform reference data, so it has no <c>SchoolId</c>; only the
/// master tenant reads and seeds it. Its regional field schemas, terminology, tax and gateway settings are TODO until the
/// product specification is in the repository, so this entity holds the identity and status only.
/// </summary>
public class CountryPack : BaseEntity
{
    public const int CodeMaxLength = 32;
    public const int NameMaxLength = 100;
    public const string GlobalDefaultCode = "GLOBAL_DEFAULT";

    private CountryPack()
    {
        // For EF Core.
        Code = string.Empty;
        Name = string.Empty;
    }

    private CountryPack(string code, string name, int version, bool isActive) : this()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(code.Length, CodeMaxLength, nameof(code));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, NameMaxLength, nameof(name));
        ArgumentOutOfRangeException.ThrowIfLessThan(version, 1, nameof(version));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Version = version;
        IsActive = isActive;
    }

    /// <summary>The pack code: a country code such as <c>AE</c>, or <c>GLOBAL_DEFAULT</c>. Set once.</summary>
    public string Code { get; private set; }

    public string Name { get; private set; }

    public int Version { get; private set; }

    /// <summary>Only active versions can be bound to a school; a deprecated version stays readable for old records.</summary>
    public bool IsActive { get; private set; }

    public static CountryPack Create(string code, string name, int version, bool isActive = true) =>
        new(code, name, version, isActive);

    public void Deprecate()
    {
        IsActive = false;
    }
}
