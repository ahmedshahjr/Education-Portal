using EducationPortal.Application.Common.Interfaces;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>The sections of one campus, for finding the section a row names within its class (EDP-32).</summary>
public sealed class ImportSections
{
    private readonly IReadOnlyList<(int Id, int ClassOfferingId, string Name)> _sections;

    private ImportSections(IReadOnlyList<(int Id, int ClassOfferingId, string Name)> sections) => _sections = sections;

    public static async Task<ImportSections> LoadAsync(IApplicationDbContext context, int campusId, CancellationToken cancellationToken)
    {
        var sections = await context.Sections.AsNoTracking()
            .Where(s => s.CampusId == campusId)
            .Select(s => new { s.Id, s.ClassOfferingId, s.Name })
            .ToListAsync(cancellationToken);

        return new ImportSections(sections.Select(s => (s.Id, s.ClassOfferingId, s.Name)).ToList());
    }

    /// <summary>The one section of the class with that name, ignoring case; <c>null</c> when there is none or more than one.</summary>
    public int? Find(int classOfferingId, string name)
    {
        var matches = _sections
            .Where(s => s.ClassOfferingId == classOfferingId && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return matches.Count == 1 ? matches[0].Id : null;
    }
}
