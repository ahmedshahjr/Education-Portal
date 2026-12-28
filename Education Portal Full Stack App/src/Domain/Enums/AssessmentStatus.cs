namespace EducationPortal.Domain.Enums;

/// <summary>
/// Where an entrance assessment or interview is. It starts Scheduled and becomes Completed once its score is recorded. Stored as its number
/// and sent over the API by name (ENG-ENUM-01..03): never change or reuse a number, and never rename a member.
/// </summary>
public enum AssessmentStatus
{
    Scheduled = 1,
    Completed = 2,
}
