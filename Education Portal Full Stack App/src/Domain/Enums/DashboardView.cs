namespace EducationPortal.Domain.Enums;

/// <summary>
/// The dashboard card set a user picks (EDP-50). A view only chooses which cards are shown; each card is still checked against
/// the module and the View right, so a view never shows a figure the user may not see.
/// </summary>
public enum DashboardView
{
    /// <summary>Every card the user may see.</summary>
    All = 0,

    /// <summary>The principal's cards: students and staff.</summary>
    Principal = 1,

    /// <summary>The accountant's cards: fees collected.</summary>
    Accountant = 2,

    /// <summary>The HR manager's cards: active staff and leave applications waiting for a decision.</summary>
    HrManager = 3,

    /// <summary>The academic coordinator's cards: active enrolments and today's absences.</summary>
    AcademicCoordinator = 4,

    /// <summary>The admissions officer's cards: enquiries still open (not yet enrolled or closed).</summary>
    Admissions = 5,
}
