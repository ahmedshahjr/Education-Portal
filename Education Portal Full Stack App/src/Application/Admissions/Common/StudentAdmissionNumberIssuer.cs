using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.ValueObjects;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>
/// The next admission number of a campus for a year: <c>ADM-CCCC-YYYY-NNNN</c>, the sequence after the latest number of that
/// campus and year (EDP-29). The unique index on (SchoolId, AdmissionNumber) makes two admissions that race to the same
/// number fail on the save, so a number is never handed out twice.
/// </summary>
public static class StudentAdmissionNumberIssuer
{
    public static async Task<string> NextAsync(IApplicationDbContext context, int schoolId, int campusId, int year, CancellationToken cancellationToken)
    {
        var campusCode = await context.Campuses
            .AsNoTracking()
            .Where(c => c.SchoolId == schoolId && c.Id == campusId)
            .Select(c => c.Code)
            .SingleAsync(cancellationToken);

        var prefix = StudentAdmissionNumber.PrefixFor(campusCode, year);
        var latest = await context.UserDetails
            .AsNoTracking()
            .Where(u => u.SchoolId == schoolId && u.AdmissionNumber != null && u.AdmissionNumber.StartsWith(prefix))
            .OrderByDescending(u => u.AdmissionNumber)
            .Select(u => u.AdmissionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var sequence = latest is null ? 1 : StudentAdmissionNumber.SequenceOf(latest) + 1;
        if (sequence > StudentAdmissionNumber.MaxSequence)
        {
            throw new EducationPortal.Application.Common.Exceptions.ValidationException([new ValidationFailure(nameof(StudentAdmissionNumber), ValidationMessages.AdmissionNumbersUsedUp)]);
        }

        return StudentAdmissionNumber.Format(campusCode, year, sequence);
    }
}
