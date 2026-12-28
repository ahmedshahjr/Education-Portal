using EducationPortal.Domain.Common;
using EducationPortal.Domain.Enums;

namespace EducationPortal.Domain.Entities;

/// <summary>
/// An achievement of a student, logged by staff and shown on the student's 360 profile (table <c>StudentAchievements</c>,
/// EDP-62). It may come from a club (<see cref="ClubId"/>) or not. Rows are not edited or deleted, so the record of an
/// award stays as it was given. Campus data: it has the school and the campus (SEC-AUTHZ-03).
/// </summary>
public class StudentAchievement : BaseAuditableEntity, ITenantOwned
{
    public const int TitleMaxLength = 150;
    public const int RemarksMaxLength = 500;

    private StudentAchievement()
    {
        // For EF Core.
        Title = string.Empty;
    }

    public static StudentAchievement Create(
        int schoolId,
        int campusId,
        int studentProfileId,
        int? clubId,
        AchievementCategory category,
        string title,
        DateOnly achievedOn,
        string? remarks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schoolId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(campusId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentProfileId);

        var trimmed = (title ?? string.Empty).Trim();
        ArgumentException.ThrowIfNullOrWhiteSpace(trimmed, nameof(title));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(trimmed.Length, TitleMaxLength, nameof(title));

        var trimmedRemarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        if (trimmedRemarks is { Length: > RemarksMaxLength })
        {
            throw new ArgumentOutOfRangeException(nameof(remarks));
        }

        return new StudentAchievement
        {
            SchoolId = schoolId,
            CampusId = campusId,
            StudentProfileId = studentProfileId,
            ClubId = clubId,
            Category = category,
            Title = trimmed,
            AchievedOn = achievedOn,
            Remarks = trimmedRemarks,
        };
    }

    public int SchoolId { get; private set; }

    public int CampusId { get; private set; }

    public int StudentProfileId { get; private set; }

    public int? ClubId { get; private set; }

    public AchievementCategory Category { get; private set; }

    public string Title { get; private set; }

    public DateOnly AchievedOn { get; private set; }

    public string? Remarks { get; private set; }
}
