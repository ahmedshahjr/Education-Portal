namespace EducationPortal.Domain.Enums;

/// <summary>
/// What an enquiry's applicant sits for: a written entrance test or a face-to-face interview. Stored as its number and sent over the API by
/// name (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum AssessmentKind
{
    Test = 1,
    Interview = 2,
}
