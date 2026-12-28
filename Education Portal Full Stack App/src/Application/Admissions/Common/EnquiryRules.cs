using EducationPortal.Application.Common.Localization;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using FluentValidation.Results;
using ValidationException = EducationPortal.Application.Common.Exceptions.ValidationException;

namespace EducationPortal.Application.Admissions.Common;

/// <summary>Refuses a change to a finished enquiry with a message the user can read, before the entity would throw (EDP-28).</summary>
public static class EnquiryRules
{
    /// <summary>The kinds of person an enquiry can be given to.</summary>
    public static readonly UserType[] OfficerTypes = [UserType.Principal, UserType.Teacher, UserType.Staff];

    public static void EnsureOpen(AdmissionEnquiry enquiry, string property)
    {
        if (enquiry.IsFinished)
        {
            throw new ValidationException([new ValidationFailure(property, ValidationMessages.EnquiryFinished)]);
        }
    }
}
