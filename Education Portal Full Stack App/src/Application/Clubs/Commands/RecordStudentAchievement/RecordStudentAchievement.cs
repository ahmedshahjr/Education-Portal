using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Models;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Clubs.Common;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Entities;
using EducationPortal.Domain.Enums;
using System.Globalization;

namespace EducationPortal.Application.Clubs.Commands.RecordStudentAchievement;

/// <summary>
/// Logs an achievement of a student on a campus the student is assigned to, optionally from a club of that campus. Achievements
/// are not edited or deleted afterwards. Needs the Academic setup module and the Create right. Audited (SEC-LOG-03).
/// </summary>
[Authorize(Module = ModuleCode.AcademicSetup, Right = AccessRight.Create)]
[Authorize(Module = ModuleCode.Clubs)]
public record RecordStudentAchievementCommand
{
    /// <summary>The school's public id. The master tenant must send it; a school user may leave it out.</summary>
    public Guid? SchoolId { get; init; }

    /// <summary>The student's person id (the id the student directory returns).</summary>
    public Guid StudentId { get; init; }

    public Guid CampusId { get; init; }

    /// <summary>The club the achievement comes from, when there is one. It must be on the same campus.</summary>
    public Guid? ClubId { get; init; }

    public AchievementCategory Category { get; init; }

    public string Title { get; init; } = string.Empty;

    public DateOnly AchievedOn { get; init; }

    public string? Remarks { get; init; }
}

public class RecordStudentAchievementCommandValidator : AbstractValidator<RecordStudentAchievementCommand>
{
    public RecordStudentAchievementCommandValidator()
    {
        RuleFor(c => c.StudentId).NotEmpty();
        RuleFor(c => c.CampusId).NotEmpty();
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Title).NotEmpty().MaximumLength(StudentAchievement.TitleMaxLength);
        RuleFor(c => c.Remarks).MaximumLength(StudentAchievement.RemarksMaxLength);
    }
}

public class RecordStudentAchievementCommandHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly ISecurityAuditLog _auditLog;
    private readonly ICurrentTenant _tenant;
    private readonly TimeProvider _timeProvider;

    public RecordStudentAchievementCommandHandler(IApplicationDbContext context, ISecurityAuditLog auditLog, ICurrentTenant tenant, ICampusAccess campusAccess, TimeProvider timeProvider)
    {
        _campusAccess = campusAccess;
        _context = context;
        _auditLog = auditLog;
        _tenant = tenant;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(RecordStudentAchievementCommand request, CancellationToken cancellationToken)
    {
        var schoolId = await SchoolScope.ResolveAsync(_context, _tenant, request.SchoolId, cancellationToken);
        var campusId = await _context.Campuses.Where(c => c.SchoolId == schoolId).ResolveIdAsync(request.CampusId, cancellationToken);
        await _campusAccess.EnsureCampusAsync(campusId, ModuleCode.AcademicSetup, AccessRight.Create, cancellationToken);

        var student = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.SchoolId == schoolId && s.UserDetails.PublicId == request.StudentId, cancellationToken);
        Guard.Against.NotFound(request.StudentId, student);
        await ClubRules.EnsureStudentOnCampusAsync(_context, student.UserDetailsId, campusId, cancellationToken);

        int? clubId = null;
        if (request.ClubId is { } clubPublicId)
        {
            var club = await _context.Clubs.FirstOrDefaultAsync(c => c.SchoolId == schoolId && c.PublicId == clubPublicId, cancellationToken);
            Guard.Against.NotFound(clubPublicId, club);
            if (club.CampusId != campusId)
            {
                throw ClubRules.Invalid("ClubId", ValidationMessages.ClubOnAnotherCampus);
            }

            clubId = club.Id;
        }

        var achievement = StudentAchievement.Create(
            schoolId, campusId, student.Id, clubId, request.Category, request.Title, request.AchievedOn, request.Remarks);
        _context.StudentAchievements.Add(achievement);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLog.WriteAsync(
            SecurityAuditEventType.StudentAchievementRecorded,
            SecurityAuditOutcome.Success,
            targetType: nameof(StudentAchievement),
            targetId: achievement.Id.ToString(CultureInfo.InvariantCulture));

        return achievement.PublicId;
    }
}
