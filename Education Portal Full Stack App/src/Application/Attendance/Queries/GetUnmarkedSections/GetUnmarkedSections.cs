using EducationPortal.Application.AcademicCalendar.Common;
using EducationPortal.Application.Attendance.Common;
using EducationPortal.Application.Common.Interfaces;
using EducationPortal.Application.Common.Localization;
using EducationPortal.Application.Common.Security;
using EducationPortal.Application.Common.Time;
using EducationPortal.Application.DataLocks.Common;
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
    private readonly IApplicationDbContext _context;
    private readonly AttendanceSectionScope _scope;
    private readonly TimeProvider _clock;
    private readonly ICurrentTenant _tenant;

    public GetUnmarkedSectionsQueryHandler(IApplicationDbContext context, TimeProvider clock, AttendanceSectionScope scope, ICurrentTenant tenant)
    {
        _tenant = tenant;
        _context = context;
        _scope = scope;
        _clock = clock;
    }

    public async Task<IReadOnlyList<UnmarkedSectionDto>> Handle(GetUnmarkedSectionsQuery request, CancellationToken cancellationToken)
    {
        // A register is not taken for a future day, so there is nothing to mark on one.
        if (request.Date > await SchoolDate.TodayAsync(_context, _clock, _tenant.SchoolId, cancellationToken))
        {
            throw CalendarRules.Invalid(nameof(request.Date), ValidationMessages.AttendanceDateInFuture);
        }

        var visible = await _scope.VisibleSectionIdsAsync(cancellationToken);

        var sections = _context.Sections.AsNoTracking()
            .Where(s => visible.Contains(s.Id))
            .Where(s => !_context.AttendanceRegisters.Any(r => r.SectionId == s.Id && r.Date == request.Date));

        return await (
            from section in sections
            join campus in _context.Campuses.AsNoTracking() on section.CampusId equals campus.Id
            orderby campus.Name, section.Name
            select new UnmarkedSectionDto(section.PublicId, section.Name, campus.PublicId, campus.Name))
            .ToListAsync(cancellationToken);
    }
}
