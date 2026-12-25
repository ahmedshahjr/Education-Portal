using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Clubs.Commands.PurgeExpiredStudentAchievements;

/// <summary>
/// The achievement retention purge (EDP-62), run by the scheduled job as the master tenant; it is not an endpoint. An achievement
/// dated inside an academic year of the same school is deleted when that year is closed and ended <see cref="RetentionYears"/>
/// years or more before today. A year that is open, or has no end date in range, is never touched (fail closed). Only the count
/// leaves this method.
/// </summary>
public sealed record PurgeExpiredStudentAchievementsCommand
{
    /// <summary>Years after the year closed that its achievements are kept.</summary>
    public int RetentionYears { get; init; } = StudentAchievementRetentionOptions.DefaultRetentionYears;

    /// <summary>The day the purge runs, in UTC.</summary>
    public DateOnly Today { get; init; }
}

public class PurgeExpiredStudentAchievementsCommandValidator : AbstractValidator<PurgeExpiredStudentAchievementsCommand>
{
    public PurgeExpiredStudentAchievementsCommandValidator()
    {
        RuleFor(c => c.RetentionYears).InclusiveBetween(1, 50);
    }
}

public class PurgeExpiredStudentAchievementsCommandHandler
{
    private readonly IApplicationDbContext _context;

    public PurgeExpiredStudentAchievementsCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Deletes the expired achievements and returns how many were removed.</summary>
    public async Task<int> Handle(PurgeExpiredStudentAchievementsCommand request, CancellationToken cancellationToken)
    {
        var cutoff = request.Today.AddYears(-request.RetentionYears);

        var expired = await (
            from achievement in _context.StudentAchievements
            join year in _context.AcademicYears.AsNoTracking()
                .Where(y => y.Status == AcademicYearStatus.Closed && y.EndDate <= cutoff)
                on achievement.SchoolId equals year.SchoolId
            where achievement.AchievedOn >= year.StartDate && achievement.AchievedOn <= year.EndDate
            select achievement).Distinct().ToListAsync(cancellationToken);

        if (expired.Count == 0)
        {
            return 0;
        }

        _context.StudentAchievements.RemoveRange(expired);
        await _context.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }
}
