using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Academics.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.DataLocks.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Security;
using EducationPortal.Domain.Constants;
using EducationPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EducationPortal.Application.Attendance.Queries.GetUnmarkedSections;

/// <summary>
/// The sections with no saved register on a day (EDP-33 "Not yet marked"), by campus then name. A user sees the sections of the
/// campuses they are assigned to; a teacher sees only the sections they are assigned to. Needs the Attendance module and the View right.
/// </summary>
[Authorize(Module = ModuleCode.Attendance, Right = AccessRight.View)]
public record GetUnmarkedSectionsQuery
{
    public DateOnly Date { get; init; }
}

public class GetUnmarkedSectionsQueryValidator : FluentValidation.AbstractValidator<GetUnmarkedSectionsQuery>
{
    public GetUnmarkedSectionsQueryValidator()
    {
        RuleFor(q => q.Date).NotEmpty();
    }
}

public class GetUnmarkedSectionsQueryHandler
{
    private readonly ICampusAccess _campusAccess;
    private readonly IApplicationDbContext _context;
    private readonly IIdentityService _identityService;
    private readonly IUser _user;
    private readonly TimeProvider _clock;

    public GetUnmarkedSectionsQueryHandler(IApplicationDbContext context, ICampusAccess campusAccess, IIdentityService identityService, IUser user, TimeProvider clock)
    {
        _campusAccess = campusAccess;
        _context = context;
        _identityService = identityService;
        _user = user;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UnmarkedSectionDto>> Handle(GetUnmarkedSectionsQuery request, CancellationToken cancellationToken)
    {
        // A register is not taken for a future day, so there is nothing to mark on one.
        if (request.Date > DataLockRules.Today(_clock))
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceDateInFuture);
        }

        var allowed = (await _campusAccess.GetAllowedCampusIdsAsync(ModuleCode.Attendance, AccessRight.View, cancellationToken))?.ToList();

        var sections = _context.Sections.AsNoTracking()
            .Where(s => allowed == null || allowed.Contains(s.CampusId))
            .Where(s => !_context.AttendanceRegisters.Any(r => r.SectionId == s.Id && r.Date == request.Date));
        if (!CourseOwnership.IsAdministrator(_user))
        {
            // A teacher sees only the sections they are assigned to. A user without a person record sees none.
            var personId = await _identityService.FindPersonIdOfAccountAsync(_user.Id ?? string.Empty) ?? -1;
            sections = sections.Where(s => _context.TeacherSectionAssignments.Any(a => a.SectionId == s.Id && a.TeacherUserDetailsId == personId));
        }

        return await (
            from section in sections
            join campus in _context.Campuses.AsNoTracking() on section.CampusId equals campus.Id
            orderby campus.Name, section.Name
            select new UnmarkedSectionDto(section.PublicId, section.Name, campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
    }
}
