using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Enums;
using EducationPortal.Domain.ValueObjects;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>
/// The two checks every new enquiry goes through, whichever form it comes from: the school's reference code (EDP-28) and the
/// duplicate rule (ticket section 5). Both read the school's own rows, so they run inside the request's tenant scope.
/// </summary>
public static class EnquiryIntake
{
    /// <summary>
    /// The next reference for the school: <c>ENQ-YYYY-NNNN</c>, the year of <paramref name="submittedAt"/> and the sequence
    /// after the school's latest code. The unique index on (SchoolId, Code) makes two creates that race to the same number
    /// fail on the save, so a code is never handed out twice.
    /// </summary>
    public static async Task<string> NextCodeAsync(IApplicationDbContext context, int schoolId, DateTimeOffset submittedAt, CancellationToken cancellationToken)
    {
        // Codes are zero-padded and the year only grows, so the largest code is the school's latest.
        var latest = await context.AdmissionEnquiries
            .AsNoTracking()
            .Where(e => e.SchoolId == schoolId)
            .OrderByDescending(e => e.Code)
            .Select(e => e.Code)
            .FirstOrDefaultAsync(cancellationToken);

        var sequence = latest is null ? 1 : EnquiryCode.SequenceOf(latest) + 1;
        if (sequence > EnquiryCode.MaxSequence)
        {
            throw new ValidationException([new ValidationFailure(nameof(EnquiryCode), ValidationMessages.EnquiryCodesUsedUp)]);
        }

        return EnquiryCode.Format(submittedAt.UtcDateTime.Year, sequence);
    }

    /// <summary>
    /// Refuses a new enquiry when the school already has an open one (not Enrolled and not Closed) with the same parent phone
    /// and the same child name, the name compared without case.
    /// </summary>
    public static async Task EnsureNoOpenDuplicateAsync(IApplicationDbContext context, int schoolId, string phone, string childName, CancellationToken cancellationToken)
    {
        var trimmedPhone = phone.Trim();
        var name = childName.Trim().ToLowerInvariant();

        var exists = await context.AdmissionEnquiries
            .AsNoTracking()
            .AnyAsync(e => e.SchoolId == schoolId
                && e.Phone == trimmedPhone
                && e.ChildName.ToLower() == name
                && e.Status != EnquiryStatus.Enrolled
                && e.Status != EnquiryStatus.Closed
                && e.Status != EnquiryStatus.Rejected, cancellationToken);

        if (exists)
        {
            throw new ValidationException([new ValidationFailure(nameof(phone), ValidationMessages.EnquiryDuplicateOpen)]);
        }
    }
}
