namespace EducationPortal.Domain.Enums;

/// <summary>The kind of leave a staff member applies for (EDP-57). The numbers are fixed; never reuse one.</summary>
public enum LeaveType
{
    /// <summary>Planned leave from the annual entitlement.</summary>
    Annual = 1,

    /// <summary>Leave for illness.</summary>
    Sick = 2,

    /// <summary>Short personal leave.</summary>
    Casual = 3,

    /// <summary>Leave for a birth or adoption.</summary>
    Parental = 4,

    /// <summary>Leave without pay.</summary>
    Unpaid = 5,
}
