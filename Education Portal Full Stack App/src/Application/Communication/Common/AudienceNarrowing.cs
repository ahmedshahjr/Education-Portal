using EducationPortal.Domain.Enums;

namespace EducationPortal.Application.Communication.Common;

/// <summary>
/// Narrows a school audience to one campus, one class level, one section or one school role (EDP-48). Every part is optional:
/// a null part narrows nothing. Ids are the internal ids, resolved by the handler from the public ids it was sent.
/// </summary>
public sealed record AudienceNarrowing(int? CampusId, ClassLevel? Grade, int? SectionId, int? RoleId)
{
    /// <summary>No narrowing: the whole audience.</summary>
    public static readonly AudienceNarrowing None = new(null, null, null, null);

    /// <summary>True when the people of the audience are narrowed (campus, class level or section). A role narrows accounts only.</summary>
    public bool NarrowsPeople => CampusId is not null || Grade is not null || SectionId is not null;

    /// <summary>True when the audience is narrowed to students of a class level or section and their parents.</summary>
    public bool NarrowsClass => Grade is not null || SectionId is not null;
}
