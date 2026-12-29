using System.Globalization;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.ValueObjects;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.StudentImport.Common;

/// <summary>
/// Gives every imported student an admission number (EDP-32): the one in the file, or the next one of the campus and the
/// year of admission, after both the school's numbers and the file's own. Admissions before 2000 get none, as the number
/// format starts there.
/// </summary>
public static class ImportAdmissionNumbers
{
    private const int FirstNumberedYear = 2000;

    public static async Task<IReadOnlyList<string?>> ForAsync(
        IApplicationDbContext context, int schoolId, int campusId, IReadOnlyList<PlannedStudent> students, CancellationToken cancellationToken)
    {
        var campusCode = await context.Campuses.AsNoTracking()
            .Where(c => c.Id == campusId)
            .Select(c => c.Code)
            .SingleAsync(cancellationToken);

        var last = new Dictionary<int, int>();
        var numbers = new List<string?>(students.Count);
        foreach (var student in students)
        {
            var year = student.Admission.AdmissionDate.Year;
            if (student.AdmissionNumber is not null || year < FirstNumberedYear)
            {
                numbers.Add(student.AdmissionNumber);
                continue;
            }

            if (!last.TryGetValue(year, out var sequence))
            {
                sequence = await LatestSequenceAsync(context, schoolId, StudentAdmissionNumber.PrefixFor(campusCode, year), students, cancellationToken);
            }

            if (++sequence > StudentAdmissionNumber.MaxSequence)
            {
                throw new ValidationException([new ValidationFailure(StudentImportColumns.AdmissionNumber, ValidationMessages.AdmissionNumbersUsedUp)]);
            }

            last[year] = sequence;
            numbers.Add(StudentAdmissionNumber.Format(campusCode, year, sequence));
        }

        return numbers;
    }

    private static async Task<int> LatestSequenceAsync(
        IApplicationDbContext context, int schoolId, string prefix, IReadOnlyList<PlannedStudent> students, CancellationToken cancellationToken)
    {
        // A deleted student keeps their number, so the soft-delete filter is off and the school is named instead.
        var stored = await context.UserDetails
            // compliance-exception: SEC-AUTHZ-03 reads deleted students' admission numbers only; the school is named in the Where and row-level security still applies
            .IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.SchoolId == schoolId && u.AdmissionNumber != null && u.AdmissionNumber.StartsWith(prefix))
            .OrderByDescending(u => u.AdmissionNumber)
            .Select(u => u.AdmissionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return students
            .Select(s => s.AdmissionNumber)
            .Append(stored)
            .OfType<string>()
            .Where(n => n.StartsWith(prefix, StringComparison.Ordinal))
            .Select(StudentAdmissionNumber.SequenceOf)
            .DefaultIfEmpty(0)
            .Max();
    }
}
