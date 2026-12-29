using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.ValueObjects;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>
/// Checks the optional admission number of the rows of one file (EDP-32): it has the school's format with the campus's code,
/// appears once in the file, and no student of the school has it, a deleted one included.
/// </summary>
public sealed class ImportAdmissionNumberRules
{
    private readonly string _campusPrefix;
    private readonly HashSet<string> _taken;
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    private ImportAdmissionNumberRules(string campusCode, HashSet<string> taken)
    {
        _campusPrefix = $"{StudentAdmissionNumber.Prefix}-{campusCode}-";
        _taken = taken;
    }

    public static async Task<ImportAdmissionNumberRules> LoadAsync(
        IApplicationDbContext context, int schoolId, int campusId, IReadOnlyList<StudentImportRow> rows, CancellationToken cancellationToken)
    {
        var campusCode = await context.Campuses.AsNoTracking()
            .Where(c => c.Id == campusId)
            .Select(c => c.Code)
            .SingleAsync(cancellationToken);

        var given = rows.Select(r => r.Cell(StudentImportColumns.AdmissionNumber)?.ToUpperInvariant()).OfType<string>().Distinct().ToList();

        // The unique index covers deleted students too, so the soft-delete filter is off and the school is named instead.
        var taken = await context.UserDetails
            // compliance-exception: SEC-AUTHZ-03 reads deleted students' admission numbers only; the school is named in the Where and row-level security still applies
            .IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.SchoolId == schoolId && u.AdmissionNumber != null && given.Contains(u.AdmissionNumber))
            .Select(u => u.AdmissionNumber!)
            .ToListAsync(cancellationToken);

        return new ImportAdmissionNumberRules(campusCode, taken.ToHashSet(StringComparer.Ordinal));
    }

    /// <summary>The message refusing the number, or <c>null</c> when it can be used. Call once per row, in file order.</summary>
    public string? Check(string number)
    {
        var value = number.ToUpperInvariant();
        if (!StudentAdmissionNumber.IsValid(value) || !value.StartsWith(_campusPrefix, StringComparison.Ordinal))
        {
            return ValidationMessages.StudentImportAdmissionNumberInvalid;
        }

        if (!_seen.Add(value))
        {
            return ValidationMessages.StudentImportAdmissionNumberRepeated;
        }

        return _taken.Contains(value) ? ValidationMessages.StudentImportAdmissionNumberTaken : null;
    }
}
