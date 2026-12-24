using EducationPortal.Domain.Common;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// A document the school asks for when it admits a child (the table <c>SchoolDocuments</c>, EDP-29, provisional admission).
/// The school sets its own list. A critical document must be in before a child is enrolled; a missing non-critical one leaves
/// the child provisional until a deadline. A name is listed once per school.
/// </summary>
public class SchoolDocument : BaseAuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 100;

    private SchoolDocument()
    {
        // For EF Core.
        Name = string.Empty;
    }

    /// <summary>Adds a document to the school's checklist.</summary>
    public static SchoolDocument Create(int schoolId, string name, bool isCritical)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, NameMaxLength);

        return new SchoolDocument
        {
            SchoolId = schoolId,
            Name = trimmed,
            IsCritical = isCritical,
        };
    }

    public int SchoolId { get; private set; }

    public string Name { get; private set; }

    public bool IsCritical { get; private set; }
}
