namespace EducationPortal.Domain.Enums;

/// <summary>
/// What a year-end promotion does with one student (EDP-38). Used in code and on the API by name; it is not stored.
/// Never change or reuse a number.
/// </summary>
public enum PromotionDecision
{
    /// <summary>Move the student to the next class.</summary>
    Promote = 1,

    /// <summary>Keep the student in the same class for the next year.</summary>
    Repeat = 2,

    /// <summary>Finish the student's schooling at the final class.</summary>
    Graduate = 3,
}
